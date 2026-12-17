using GeometriaFactory.Infrastructure.AI;
using GeometriaFactory.Infrastructure.AI.Configuration;
using GeometriaFactory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;

namespace GeometriaFactory.Api.Composition;

/// <summary>Estado de la superficie de configuración (`ADR-14016`, condición 6).</summary>
public enum AiSurfaceState
{
    SinConfigurar = 1,
    Apagada = 2,
    Encendida = 3,
    ConFallas = 4,
}

/// <summary>La última falla del modelo desde el último pedido bueno: lo que el administrador se entera.</summary>
public sealed record AiFailure(DateTimeOffset At, string Kind, long Count);

/// <summary>
/// La configuración vigente, ya armada. INMUTABLE: un pedido en curso sigue con la foto que tomó aunque el
/// administrador cambie de proveedor en el medio.
/// </summary>
public sealed record AiSnapshot(
    AiConfigurationRow? Row,
    AiOptions Options,
    IChatClient? Client,
    IChatClient? HintsClient,
    IChatClient? ConceptsClient,
    bool ConceptsModelRequested,
    string? MissingForConcepts,
    bool KeyUnreadable,
    string ClientKey)
{
    public static AiSnapshot Unconfigured { get; } = new(null, new AiOptions(), null, null, null, false, null, false, string.Empty);

    public bool HintsOffered => Row is not null && Row.Hints != HintsMode.NoSeOfrecen;

    public bool ConceptsOffered => Row is not null && Row.Concepts != ConceptsMode.NoSeOfrece;
}

/// <summary>
/// EL CLIENTE DEL MODELO SE REARMA EN CALIENTE (`ADR-14016`, condición 2): el servicio lee la fila vigente y,
/// si cambió la conexión, arma el cliente nuevo y lo publica. Vale también para la primera activación:
/// nada pide reiniciar.
/// </summary>
/// <remarks>
/// <para>
/// EL CLIENTE VIEJO NO SE CIERRA AL INSTANTE: un pedido en curso lo sigue usando. Se cierra pasado un plazo
/// mayor que el de la precarga, que es el pedido más largo que el servicio le hace a un modelo.
/// </para>
/// <para>
/// UN <see cref="IChatClient"/> REGISTRADO EN LA COMPOSICIÓN —el doble de las pruebas— reemplaza al que arma
/// la fábrica. Ningún registro de producción lo agrega.
/// </para>
/// </remarks>
public sealed class AiRuntime : IDisposable
{
    private static readonly TimeSpan RetireAfter = ModelWarmup.DefaultTimeout + TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopes;
    private readonly IModelClientFactory _factory;
    private readonly AiKeyProtector _protector;
    private readonly ILogger<AiRuntime> _logger;
    private readonly IChatClient? _override;
    private readonly SemaphoreSlim _reload = new(1, 1);
    private readonly Lock _failureLock = new();

    private AiSnapshot _current = AiSnapshot.Unconfigured;
    private AiFailure? _failure;

    public AiRuntime(
        IServiceScopeFactory scopes,
        IModelClientFactory factory,
        AiKeyProtector protector,
        IgnoredAiSettings ignored,
        ILogger<AiRuntime> logger,
        IServiceProvider services)
    {
        _scopes = scopes;
        _factory = factory;
        _protector = protector;
        _logger = logger;
        _override = services.GetService<IChatClient>();
        Ignored = ignored;
    }

    public AiSnapshot Current => Volatile.Read(ref _current);

    public IgnoredAiSettings Ignored { get; }

    public AiFailure? LastFailure
    {
        get
        {
            lock (_failureLock)
            {
                return _failure;
            }
        }
    }

    public AiSurfaceState State
    {
        get
        {
            var snapshot = Current;

            if (snapshot.Row is null || string.IsNullOrEmpty(snapshot.Row.Endpoint) || string.IsNullOrEmpty(snapshot.Row.Model))
            {
                return snapshot.Row is { Enabled: true } ? AiSurfaceState.ConFallas : AiSurfaceState.SinConfigurar;
            }

            if (!snapshot.Row.Enabled)
            {
                return AiSurfaceState.Apagada;
            }

            return snapshot.KeyUnreadable || LastFailure is not null ? AiSurfaceState.ConFallas : AiSurfaceState.Encendida;
        }
    }

    /// <summary>Para <c>/salud</c>, que es anónimo: sólo «disponible» o «degradada» (condición 6).</summary>
    public string HealthDisplay => State == AiSurfaceState.Encendida && Current.Client is not null ? "disponible" : "degradada";

    /// <summary>Lee la fila y publica la foto nueva. Una falla de la base deja la foto anterior y se registra.</summary>
    public async Task ReloadAsync(CancellationToken cancellationToken = default)
    {
        await _reload.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            AiConfigurationRow? row;

            using (var scope = _scopes.CreateScope())
            {
                var store = scope.ServiceProvider.GetRequiredService<GeometriaFactoryDbContext>();
                row = await store.AiConfiguration.SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);

                // ROTACIÓN DE LA LLAVE: la clave cifrada con la anterior se recifra con la vigente.
                if (row is not null && _protector.NeedsRotation(row.KeyFingerprint)
                    && _protector.TryUnprotect(row.EncryptedKey, row.KeyFingerprint) is { } rotated)
                {
                    (row.EncryptedKey, row.KeyFingerprint) = _protector.Protect(rotated);
                    await store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                    _logger.LogInformation("Configuración de IA: la clave del servidor se recifró con la llave vigente.");
                }
            }

            var previous = Current;
            var next = Build(row, previous);
            Volatile.Write(ref _current, next);

            if (!ReferenceEquals(previous.Client, next.Client))
            {
                lock (_failureLock)
                {
                    _failure = null;
                }

                Retire(previous.Client);

                // PRECARGA AL ENCENDER O AL CAMBIAR DE MODELO, Y AL ARRANCAR ENCENDIDA (condición 4). Sólo en
                // Ollama: un servicio externo no tiene modelo que cargar y cobraría el pedido.
                if (next.Client is not null && _override is null && next.Row!.ServerKind == ModelServerKind.Ollama)
                {
                    _ = Task.Run(() => ModelWarmup.RunAsync(next.Client, ModelWarmup.DefaultTimeout, _logger), CancellationToken.None);
                }
            }
        }
        catch (Exception exception) when (exception is DbUpdateException or InvalidOperationException or Microsoft.Data.Sqlite.SqliteException)
        {
            _logger.LogError(exception, "Configuración de IA: no se pudo leer la fila; sigue la configuración anterior.");
        }
        finally
        {
            _reload.Release();
        }
    }

    /// <summary>Lo llama el cliente envuelto cuando el modelo falla: el administrador lo ve en el panel.</summary>
    public void ReportFailure(string kind)
    {
        lock (_failureLock)
        {
            _failure = new(DateTimeOffset.UtcNow, kind, (_failure?.Count ?? 0) + 1);
        }

        _logger.LogWarning("Configuración de IA: el modelo falló ({Kind}). El panel del administrador lo muestra.", kind);
    }

    public void ReportSuccess()
    {
        lock (_failureLock)
        {
            _failure = null;
        }
    }

    public void Dispose()
    {
        Current.Client?.Dispose();
        _reload.Dispose();
    }

    private AiSnapshot Build(AiConfigurationRow? row, AiSnapshot previous)
    {
        if (row is null)
        {
            return _override is null ? AiSnapshot.Unconfigured : AiSnapshot.Unconfigured with { HintsClient = Wrap(_override) };
        }

        var options = new AiOptions
        {
            Endpoint = row.Endpoint,
            Model = row.Model,
            TimeoutSeconds = row.TimeoutSeconds,
            MaxObservations = row.MaxObservations,
            KeepAlive = row.KeepAlive,
            HintsEnabled = row.Hints != HintsMode.NoSeOfrecen,
            ConceptsEnabled = row.Concepts != ConceptsMode.NoSeOfrece,
            ConceptsModelWriter = row.Concepts == ConceptsMode.RedactaLaIa,
            OnlyLaboratoryNetwork = row.Location != ServerLocation.ServicioExterno,
        };

        var key = row.EncryptedKey is null ? null : _protector.TryUnprotect(row.EncryptedKey, row.KeyFingerprint);
        var keyUnreadable = row.EncryptedKey is not null && key is null;
        var clientKey = string.Join('|', row.ServerKind, row.Endpoint, row.Model, row.EncryptedKey, row.KeepAlive, row.Enabled, row.Location);

        IChatClient? client = null;

        if (row.Enabled && !keyUnreadable && ModelServerAddress.CheckForm(row.Endpoint, out var endpoint) == AddressVerdict.Valida
            && !string.IsNullOrWhiteSpace(row.Model))
        {
            client = previous.ClientKey == clientKey && previous.Client is not null
                ? previous.Client
                : Wrap(_override ?? _factory.Create(row.ServerKind, endpoint!, row.Model, key, options));
        }

        var testDouble = _override is null ? null : Wrap(_override);

        return new AiSnapshot(
            row,
            options,
            client,
            HintsClient: testDouble ?? (row.Hints == HintsMode.RedactadasPorIa ? client : null),
            ConceptsClient: testDouble ?? client,
            ConceptsModelRequested: row.Concepts == ConceptsMode.RedactaLaIa,
            MissingForConcepts: client is not null || testDouble is not null ? null : MissingOf(row, keyUnreadable),
            keyUnreadable,
            clientKey);
    }

    private static string MissingOf(AiConfigurationRow row, bool keyUnreadable) =>
        string.IsNullOrWhiteSpace(row.Endpoint) ? "el servidor de modelos"
        : string.IsNullOrWhiteSpace(row.Model) ? "el modelo"
        : keyUnreadable ? "la clave del servidor"
        : "el encendido de la IA";

    private FailureReportingChatClient Wrap(IChatClient inner) => new(inner, this, ownsInner: !ReferenceEquals(inner, _override));

    private void Retire(IChatClient? client)
    {
        if (client is null)
        {
            return;
        }

        _ = Task.Delay(RetireAfter).ContinueWith(_ => client.Dispose(), TaskScheduler.Default);
    }
}

/// <summary>
/// LA FALLA DEL MODELO SE AVISA AL ADMINISTRADOR Y NO ROMPE LA CONSOLA: este envoltorio la anota y la deja
/// seguir; los redactores ya caen a la plantilla o a la ficha (REQ-IA-07).
/// </summary>
public sealed class FailureReportingChatClient(IChatClient inner, AiRuntime runtime, bool ownsInner) : DelegatingChatClient(inner)
{
    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await base.GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);
            runtime.ReportSuccess();
            return response;
        }
        catch (OperationCanceledException)
        {
            // EL PLAZO DEL PEDIDO SE VENCIÓ: «tardó demasiado» también es algo que el administrador tiene que ver.
            runtime.ReportFailure("fuera-de-tiempo");
            throw;
        }
        catch (Exception exception)
        {
            runtime.ReportFailure(exception is HttpRequestException { Message: ModelClientFactory.NotAllowed } ? ModelClientFactory.NotAllowed : "sin-respuesta");
            throw;
        }
    }

    // EL DOBLE DE LAS PRUEBAS LO CIERRA EL CONTENEDOR, no el retiro de una foto vieja.
    protected override void Dispose(bool disposing)
    {
        if (ownsInner)
        {
            base.Dispose(disposing);
        }
    }
}
