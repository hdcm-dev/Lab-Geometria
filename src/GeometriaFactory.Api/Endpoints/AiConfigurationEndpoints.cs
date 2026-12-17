using System.Diagnostics;
using System.Security.Claims;
using GeometriaFactory.Api.Composition;
using GeometriaFactory.Application.Accounts;
using GeometriaFactory.Application.Ports;
using GeometriaFactory.Contracts.Ai;
using GeometriaFactory.Contracts.Errors;
using GeometriaFactory.Domain.Values;
using GeometriaFactory.Infrastructure.AI;
using GeometriaFactory.Infrastructure.AI.Configuration;
using GeometriaFactory.Infrastructure.Persistence;
using GeometriaFactory.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;

namespace GeometriaFactory.Api.Endpoints;

/// <summary>
/// El panel «Configuración de IA» del administrador (`ADR-14016`, `Wireframes-Configuracion-De-IA.md`).
/// Cada bloque guarda lo suyo; todo cambio deja su renglón en «Cambios recientes» y rige desde el próximo
/// pedido, sin reiniciar.
/// </summary>
public static class AiConfigurationEndpoints
{
    public const string Route = "/configuracion-ia";
    public const string FeaturesRoute = "/ia/funciones";

    private const int RecentChanges = 10;

    public static IEndpointRouteBuilder MapAiConfigurationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        // ---- Lo que la Web necesita para dibujar: dos booleanos, sin dirección, modelo ni clave -------
        endpoints.MapGet(FeaturesRoute, (AiRuntime runtime) =>
            Results.Ok(new AiFeaturesView(runtime.Current.HintsOffered, runtime.Current.ConceptsOffered)))
            .WithName("AiFeatures")
            .WithSummary("Qué funciones de IA ofrece el laboratorio")
            .Produces<AiFeaturesView>(StatusCodes.Status200OK)
            .AllowAnonymous();

        var group = endpoints.MapGroup(Route).RequireAuthorization();

        // EN LA RUTA Y NO EN EL GRUPO: el grupo con ruta vacía publicaría `/configuracion-ia/`, con barra final.
        endpoints.MapGet(Route, async (HttpContext context, AiRuntime runtime, AiKeyProtector protector, GeometriaFactoryDbContext store, ISystemClock clock, CancellationToken ct) =>
            !IsAdministrator(context.User)
                ? ContractTranslation.Problem(ApplicationConditionCode.AdministratorRoleRequired, clock.UtcNow)
                : Results.Ok(await ViewAsync(runtime, protector, store, ct).ConfigureAwait(false)))
            .WithName("GetAiConfiguration")
            .WithSummary("La configuración de IA del laboratorio, sin la clave")
            .Produces<AiConfigurationView>(StatusCodes.Status200OK)
            .RequireAuthorization();

        group.MapPut("/funciones", (AiFunctionsRequest request, HttpContext context, AiRuntime runtime, AiKeyProtector protector, GeometriaFactoryDbContext store, ISystemClock clock, CancellationToken ct) =>
            EditAsync(context, runtime, protector, store, clock, ct, row =>
            {
                if (!Enum.TryParse<HintsMode>(request?.Pistas, out var hints) || !Enum.IsDefined(hints)
                    || !Enum.TryParse<ConceptsMode>(request?.Conceptos, out var concepts) || !Enum.IsDefined(concepts))
                {
                    return Required(clock, nameof(AiFunctionsRequest.Pistas), nameof(AiFunctionsRequest.Conceptos));
                }

                var usesModel = hints == HintsMode.RedactadasPorIa || concepts == ConceptsMode.RedactaLaIa;

                if (usesModel && (string.IsNullOrEmpty(row.Endpoint) || string.IsNullOrEmpty(row.Model)))
                {
                    return Rejected(clock, "Para que redacte la IA, primero guardá un servidor de modelos y un modelo.");
                }

                // CONDICIÓN 5: con un servicio externo, la pregunta del alumno no sale.
                if (row.Location == ServerLocation.ServicioExterno && concepts == ConceptsMode.RedactaLaIa)
                {
                    return Rejected(clock, "La redacción de conceptos con IA no está disponible con un servicio externo: mandaría afuera la pregunta que escribe el alumno.");
                }

                if (row.Enabled && row.Location == ServerLocation.ServicioExterno && hints == HintsMode.RedactadasPorIa
                    && row.Hints != HintsMode.RedactadasPorIa && !request!.ConfirmoServicioExterno)
                {
                    return Unconfirmed(clock);
                }

                row.Hints = hints;
                row.Concepts = concepts;
                return null;
            }))
            .WithName("SaveAiFunctions")
            .WithSummary("Guarda cómo se ofrecen las pistas y el asistente de conceptos");

        group.MapPut("/servidor", (AiServerRequest request, HttpContext context, AiRuntime runtime, AiKeyProtector protector, GeometriaFactoryDbContext store, ISystemClock clock, CancellationToken ct) =>
            EditAsync(context, runtime, protector, store, clock, ct, async row =>
            {
                if (!Enum.TryParse<ModelServerKind>(request?.TipoDeServidor, out var kind) || !Enum.IsDefined(kind))
                {
                    return Required(clock, nameof(AiServerRequest.TipoDeServidor));
                }

                var form = ModelServerAddress.CheckForm(request!.Direccion, out var endpoint);

                if (form != AddressVerdict.Valida)
                {
                    return form == AddressVerdict.SinForma
                        ? Required(clock, nameof(AiServerRequest.Direccion))
                        : Rejected(clock, AddressMessage(form));
                }

                var (verdict, location) = await ModelServerAddress.LocateAsync(endpoint!, ct).ConfigureAwait(false);

                if (verdict != AddressVerdict.Valida)
                {
                    return Rejected(clock, AddressMessage(verdict));
                }

                if (!string.IsNullOrEmpty(request.Clave) && !protector.IsAvailable)
                {
                    // SIN LA LLAVE DEL DESPLIEGUE NO HAY DÓNDE GUARDAR LA CLAVE: se avisa y no se guarda en claro.
                    return Results.Json(
                        new ErrorResponse(ErrorCode.ServiceUnavailable, $"Falta la llave del despliegue ({AiSecretOptions.SectionName}__{nameof(AiSecretOptions.EncryptionKey)}) para guardar la clave cifrada.", [new ErrorDetail(nameof(AiServerRequest.Clave))], clock.UtcNow),
                        statusCode: StatusCodes.Status503ServiceUnavailable);
                }

                var serverChanged = row.ServerKind != kind || !string.Equals(row.Endpoint, endpoint!.ToString(), StringComparison.Ordinal);

                // UNA CLAVE NO SE MANDA A UN SERVIDOR DISTINTO DEL QUE LA RECIBIÓ (condición 7).
                if (serverChanged || request.QuitarClave)
                {
                    (row.EncryptedKey, row.KeyFingerprint, row.KeySavedAt) = (null, null, null);
                }

                if (!string.IsNullOrEmpty(request.Clave))
                {
                    (row.EncryptedKey, row.KeyFingerprint) = protector.Protect(request.Clave);
                    row.KeySavedAt = clock.UtcNow;
                }

                if (serverChanged)
                {
                    (row.ConnectionCheckedAt, row.ConnectionResult, row.ModelCheckedAt, row.ModelResult) = (null, null, null, null);
                }

                // PASAR A UN SERVICIO EXTERNO APAGA LA IA Y PIDE CONFIRMAR (condición 5).
                if (location == ServerLocation.ServicioExterno && row.Location != ServerLocation.ServicioExterno)
                {
                    row.Enabled = false;

                    if (row.Concepts == ConceptsMode.RedactaLaIa)
                    {
                        row.Concepts = ConceptsMode.Fichas;
                    }
                }

                row.ServerKind = kind;
                row.Endpoint = endpoint!.ToString();
                row.Location = location;

                if (kind != ModelServerKind.Ollama)
                {
                    row.KeepAlive = AiOptions.DefaultKeepAlive;
                }

                return null;
            }))
            .WithName("SaveAiServer")
            .WithSummary("Guarda el servidor de modelos; la clave se cifra y no se vuelve a mostrar");

        group.MapPut("/modelo", (AiModelRequest request, HttpContext context, AiRuntime runtime, AiKeyProtector protector, GeometriaFactoryDbContext store, ISystemClock clock, CancellationToken ct) =>
            EditAsync(context, runtime, protector, store, clock, ct, row =>
            {
                if (string.IsNullOrEmpty(row.Endpoint))
                {
                    return Rejected(clock, "Para elegir el modelo, primero guardá el servidor.");
                }

                if (string.IsNullOrWhiteSpace(request?.Modelo) || request.Modelo.Trim().Length > 256)
                {
                    return Required(clock, nameof(AiModelRequest.Modelo));
                }

                // EL TOPE QUEDA DEBAJO DE LOS 10 s CON QUE LA WEB ESPERA AL SERVICIO DE DATOS (`AiOptions.TimeoutSeconds`).
                if (request.TiempoSegundos is { } seconds && (seconds < 1 || seconds > 9.5))
                {
                    return Required(clock, nameof(AiModelRequest.TiempoSegundos));
                }

                if (request.MaxObservaciones is { } max && (max < 1 || max > 20))
                {
                    return Required(clock, nameof(AiModelRequest.MaxObservaciones));
                }

                if (request.Permanencia is { } keepAlive && OllamaRequestDefaults.HasInvalidKeepAlive(new AiOptions { KeepAlive = keepAlive }))
                {
                    return Required(clock, nameof(AiModelRequest.Permanencia));
                }

                var model = request.Modelo.Trim();

                if (!string.Equals(row.Model, model, StringComparison.Ordinal))
                {
                    (row.ModelCheckedAt, row.ModelResult) = (null, null);
                }

                row.Model = model;
                row.TimeoutSeconds = request.TiempoSegundos ?? row.TimeoutSeconds;
                row.MaxObservations = request.MaxObservaciones ?? row.MaxObservations;
                row.KeepAlive = string.IsNullOrWhiteSpace(request.Permanencia) ? row.KeepAlive : request.Permanencia.Trim();
                return null;
            }))
            .WithName("SaveAiModel")
            .WithSummary("Guarda el modelo y sus límites");

        group.MapPut("/interruptor", (AiSwitchRequest request, HttpContext context, AiRuntime runtime, AiKeyProtector protector, GeometriaFactoryDbContext store, ISystemClock clock, CancellationToken ct) =>
            EditAsync(context, runtime, protector, store, clock, ct, row =>
            {
                if (request?.Encendida == true)
                {
                    if (string.IsNullOrEmpty(row.Endpoint) || string.IsNullOrEmpty(row.Model))
                    {
                        return Rejected(clock, "Para encenderla, primero guardá un servidor de modelos y un modelo.");
                    }

                    if (row.Location == ServerLocation.ServicioExterno && !row.Enabled && !request.ConfirmoServicioExterno)
                    {
                        return Unconfirmed(clock);
                    }
                }

                row.Enabled = request?.Encendida == true;
                return null;
            }))
            .WithName("SwitchAi")
            .WithSummary("Apaga o enciende la IA sin perder la configuración");

        group.MapPost("/verificar-conexion", async (HttpContext context, AiRuntime runtime, AiKeyProtector protector, IModelClientFactory factory, GeometriaFactoryDbContext store, ISystemClock clock, CancellationToken ct) =>
        {
            if (!IsAdministrator(context.User))
            {
                return ContractTranslation.Problem(ApplicationConditionCode.AdministratorRoleRequired, clock.UtcNow);
            }

            var row = await store.AiConfiguration.SingleOrDefaultAsync(ct).ConfigureAwait(false);

            if (row is null || ModelServerAddress.CheckForm(row.Endpoint, out var endpoint) != AddressVerdict.Valida)
            {
                return Rejected(clock, "Para verificar, primero guardá la dirección del servidor.");
            }

            var listing = await factory.ListModelsAsync(row.ServerKind, endpoint!, protector.TryUnprotect(row.EncryptedKey, row.KeyFingerprint), ct).ConfigureAwait(false);
            (row.ConnectionCheckedAt, row.ConnectionResult) = (clock.UtcNow, listing.Outcome);
            await store.SaveChangesAsync(ct).ConfigureAwait(false);

            return Results.Ok(new AiConnectionCheckResponse(listing.Outcome, listing.Models, listing.Milliseconds));
        })
        .WithName("CheckAiConnection")
        .WithSummary("Verifica la conexión con el servidor guardado y lista sus modelos")
        .Produces<AiConnectionCheckResponse>(StatusCodes.Status200OK);

        group.MapPost("/verificar-modelo", async (HttpContext context, AiRuntime runtime, AiKeyProtector protector, IModelClientFactory factory, GeometriaFactoryDbContext store, ISystemClock clock, ILoggerFactory logs, CancellationToken ct) =>
        {
            if (!IsAdministrator(context.User))
            {
                return ContractTranslation.Problem(ApplicationConditionCode.AdministratorRoleRequired, clock.UtcNow);
            }

            var row = await store.AiConfiguration.SingleOrDefaultAsync(ct).ConfigureAwait(false);

            if (row is null || string.IsNullOrEmpty(row.Model) || ModelServerAddress.CheckForm(row.Endpoint, out var endpoint) != AddressVerdict.Valida)
            {
                return Rejected(clock, "Para verificar el modelo, primero guardá el servidor y el modelo.");
            }

            var started = Stopwatch.GetTimestamp();
            var options = runtime.Current.Options;
            using var client = factory.Create(row.ServerKind, endpoint!, row.Model, protector.TryUnprotect(row.EncryptedKey, row.KeyFingerprint), options);

            // LA MISMA PRUEBA QUE LA PRECARGA: un mensaje corto con el plazo de un modelo frío.
            var outcome = await ModelWarmup.RunAsync(client, ModelWarmup.DefaultTimeout, logs.CreateLogger("ConfiguracionDeIa"), ct).ConfigureAwait(false);
            var result = outcome switch
            {
                WarmupOutcome.Loaded => "ok",
                WarmupOutcome.TimedOut => "fuera-de-tiempo",
                _ => "sin-respuesta",
            };

            (row.ModelCheckedAt, row.ModelResult) = (clock.UtcNow, result);
            await store.SaveChangesAsync(ct).ConfigureAwait(false);

            if (result == "ok" && row.Enabled)
            {
                runtime.ReportSuccess();
            }

            return Results.Ok(new AiModelCheckResponse(result, (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds));
        })
        .WithName("CheckAiModel")
        .WithSummary("Verifica que el modelo guardado conteste")
        .Produces<AiModelCheckResponse>(StatusCodes.Status200OK);

        return endpoints;
    }

    private static Task<IResult> EditAsync(HttpContext context, AiRuntime runtime, AiKeyProtector protector, GeometriaFactoryDbContext store, ISystemClock clock, CancellationToken ct, Func<AiConfigurationRow, IResult?> edit) =>
        EditAsync(context, runtime, protector, store, clock, ct, row => Task.FromResult(edit(row)));

    /// <summary>
    /// Toda edición: comprueba el papel, aplica, anota cada campo que cambió (sin la clave) y publica la foto
    /// nueva. La fila nace en la primera edición: la migración no siembra nada (condición 1).
    /// </summary>
    private static async Task<IResult> EditAsync(HttpContext context, AiRuntime runtime, AiKeyProtector protector, GeometriaFactoryDbContext store, ISystemClock clock, CancellationToken ct, Func<AiConfigurationRow, Task<IResult?>> edit)
    {
        if (!IsAdministrator(context.User))
        {
            return ContractTranslation.Problem(ApplicationConditionCode.AdministratorRoleRequired, clock.UtcNow);
        }

        var row = await store.AiConfiguration.SingleOrDefaultAsync(ct).ConfigureAwait(false);
        var isNew = row is null;
        row ??= new AiConfigurationRow { UpdatedAt = clock.UtcNow };
        var before = Audited(row);

        if (await edit(row).ConfigureAwait(false) is { } refusal)
        {
            return refusal;
        }

        var after = Audited(row);
        var account = Guid.TryParse(context.User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id) ? id : (Guid?)null;
        var changes = after.Where(pair => before[pair.Key] != pair.Value).ToArray();

        if (changes.Length > 0)
        {
            row.UpdatedAt = clock.UtcNow;

            if (isNew)
            {
                store.AiConfiguration.Add(row);
            }

            store.AiConfigurationChanges.AddRange(changes.Select(pair => new AiConfigurationChangeRow
            {
                At = clock.UtcNow,
                AccountId = account,
                Field = pair.Key,
                Before = before[pair.Key],
                After = pair.Value,
            }));

            await store.SaveChangesAsync(ct).ConfigureAwait(false);
            await runtime.ReloadAsync(ct).ConfigureAwait(false);
        }

        return Results.Ok(await ViewAsync(runtime, protector, store, ct).ConfigureAwait(false));
    }

    /// <summary>Lo que se anota de cada campo. LA CLAVE, NUNCA: sólo si está cargada (condición 9).</summary>
    private static Dictionary<string, string?> Audited(AiConfigurationRow row) => new()
    {
        ["Pistas"] = row.Hints.ToString(),
        ["Conceptos"] = row.Concepts.ToString(),
        ["TipoDeServidor"] = row.ServerKind.ToString(),
        ["Direccion"] = NullIfEmpty(row.Endpoint),
        ["Clave"] = row.EncryptedKey is null ? null : $"cargada el {row.KeySavedAt:yyyy-MM-dd HH:mm}",
        ["Modelo"] = NullIfEmpty(row.Model),
        ["TiempoSegundos"] = row.TimeoutSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
        ["MaxObservaciones"] = row.MaxObservations.ToString(System.Globalization.CultureInfo.InvariantCulture),
        ["Permanencia"] = row.KeepAlive,
        ["Encendida"] = row.Enabled ? "sí" : "no",
    };

    private static async Task<AiConfigurationView> ViewAsync(AiRuntime runtime, AiKeyProtector protector, GeometriaFactoryDbContext store, CancellationToken ct)
    {
        var row = await store.AiConfiguration.AsNoTracking().SingleOrDefaultAsync(ct).ConfigureAwait(false) ?? new AiConfigurationRow();
        var changes = await store.AiConfigurationChanges.AsNoTracking()
            .OrderByDescending(change => change.Id)
            .Take(RecentChanges)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        var failure = runtime.LastFailure;

        // «INCOMPLETA» LA CALCULA EL SERVICIO, NO LA PANTALLA: hay servidor guardado y falta el modelo, o la
        // clave siendo un servicio externo (wireframe de configuración de IA, §5.1).
        var state = runtime.State == AiSurfaceState.SinConfigurar && !string.IsNullOrEmpty(row.Endpoint)
            ? "Incompleta"
            : runtime.State.ToString();

        return new AiConfigurationView(
            state,
            row.Hints.ToString(),
            row.Concepts.ToString(),
            row.ServerKind.ToString(),
            NullIfEmpty(row.Endpoint),
            row.Location?.ToString(),
            row.EncryptedKey is not null,
            row.KeySavedAt,
            protector.IsAvailable,
            NullIfEmpty(row.Model),
            row.TimeoutSeconds,
            row.MaxObservations,
            row.KeepAlive,
            row.ConnectionCheckedAt is { } connectionAt ? new AiCheckView(connectionAt, row.ConnectionResult ?? string.Empty) : null,
            row.ModelCheckedAt is { } modelAt ? new AiCheckView(modelAt, row.ModelResult ?? string.Empty) : null,
            failure is null ? null : new AiFailureView(failure.At, failure.Kind, failure.Count),
            runtime.Ignored.Names,
            changes.Select(change => new AiChangeView(change.At, change.Field, change.Before, change.After)).ToArray());
    }

    private static string AddressMessage(AddressVerdict verdict) => verdict switch
    {
        AddressVerdict.ConUsuarioORuta => "La dirección va con http o https, sin usuario y sin ruta: la ruta la pone el laboratorio.",
        AddressVerdict.NoResuelve => "No encontramos ese servidor: revisá el nombre.",
        _ => "Esa dirección no se admite: el bucle local es el propio laboratorio y el enlace local no es un servidor de modelos.",
    };

    private static IResult Required(ISystemClock clock, params string[] fields) =>
        Results.Json(
            new ErrorResponse(ErrorCode.RequiredFieldMissing, "Falta un dato o no tiene la forma que se pide.", fields.Select(field => new ErrorDetail(field)).ToArray(), clock.UtcNow),
            statusCode: StatusCodes.Status400BadRequest);

    private static IResult Rejected(ISystemClock clock, string message) =>
        Results.Json(new ErrorResponse(ErrorCode.UnclassifiedError, message, [], clock.UtcNow), statusCode: StatusCodes.Status409Conflict);

    private static IResult Unconfirmed(ISystemClock clock) =>
        Results.Json(
            new ErrorResponse(ErrorCode.ConfirmationMismatch, "Con un servicio externo, algo empieza a salir del laboratorio: hace falta confirmarlo.", [new ErrorDetail("ConfirmoServicioExterno")], clock.UtcNow),
            statusCode: StatusCodes.Status400BadRequest);

    private static bool IsAdministrator(ClaimsPrincipal principal) =>
        Enum.TryParse<Role>(principal.FindFirstValue(AccessTokenIssuer.RoleClaim), ignoreCase: false, out var role) && role == Role.Administrator;

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;
}
