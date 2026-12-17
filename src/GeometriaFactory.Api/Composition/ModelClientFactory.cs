using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text.Json;
using GeometriaFactory.Infrastructure.AI;
using GeometriaFactory.Infrastructure.AI.Configuration;
using Microsoft.Extensions.AI;

namespace GeometriaFactory.Api.Composition;

/// <summary>Lo que devolvió «Verificar conexión»: el resultado y los modelos que ofrece el servidor.</summary>
public sealed record ModelListing(string Outcome, IReadOnlyList<string> Models, long Milliseconds);

/// <summary>Arma el cliente del modelo según el tipo de servidor (`ADR-14016`, condición 5).</summary>
public interface IModelClientFactory
{
    IChatClient Create(ModelServerKind kind, Uri endpoint, string model, string? key, AiOptions options);

    Task<ModelListing> ListModelsAsync(ModelServerKind kind, Uri endpoint, string? key, CancellationToken cancellationToken);
}

/// <summary>
/// TODA CONEXIÓN AL SERVIDOR DE MODELOS PASA POR <see cref="GuardedHandler"/> (`ADR-14016`, condición 8):
/// resuelve el nombre al conectar, conecta sólo a una dirección admitida y no sigue redirecciones. Así la
/// resolución que cambia entre guardar y conectar no lleva al bucle local ni al enlace local.
/// </summary>
public sealed class ModelClientFactory : IModelClientFactory
{
    /// <summary>Plazo de «Verificar conexión»: listar modelos no carga ninguno.</summary>
    public static readonly TimeSpan ListingTimeout = TimeSpan.FromSeconds(10);

    public const string NotAllowed = "direccion-no-permitida";

    public IChatClient Create(ModelServerKind kind, Uri endpoint, string model, string? key, AiOptions options)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        ArgumentNullException.ThrowIfNull(options);

        return kind == ModelServerKind.CompatibleConOpenAi
            ? new OpenAiCompatibleChatClient(NewHttpClient(endpoint, key, options.OnlyLaboratoryNetwork), model)
            : OllamaRequestDefaults.CreateChatClient(options, endpoint, GuardedHandler(options.OnlyLaboratoryNetwork), key);
    }

    public async Task<ModelListing> ListModelsAsync(ModelServerKind kind, Uri endpoint, string? key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        var started = Stopwatch.GetTimestamp();
        using var http = NewHttpClient(endpoint, key);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(ListingTimeout);

        try
        {
            using var response = await http.GetAsync(kind == ModelServerKind.CompatibleConOpenAi ? "v1/models" : "api/tags", limit.Token).ConfigureAwait(false);

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                return new("clave-rechazada", [], Elapsed(started));
            }

            if (!response.IsSuccessStatusCode)
            {
                return new("respuesta-inesperada", [], Elapsed(started));
            }

            using var document = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(limit.Token).ConfigureAwait(false), cancellationToken: limit.Token).ConfigureAwait(false);
            var (list, name) = kind == ModelServerKind.CompatibleConOpenAi ? ("data", "id") : ("models", "name");
            var models = document.RootElement.TryGetProperty(list, out var items) && items.ValueKind == JsonValueKind.Array
                ? items.EnumerateArray()
                    .Select(item => item.TryGetProperty(name, out var value) ? value.GetString() : null)
                    .OfType<string>()
                    .Order(StringComparer.Ordinal)
                    .ToArray()
                : [];

            return new("ok", models, Elapsed(started));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new("sin-respuesta", [], Elapsed(started));
        }
        catch (HttpRequestException exception) when (exception.Message == NotAllowed)
        {
            return new(NotAllowed, [], Elapsed(started));
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            return new(exception is JsonException ? "respuesta-inesperada" : "sin-respuesta", [], Elapsed(started));
        }
    }

    /// <summary>
    /// El manejador de toda conexión al servidor de modelos (condición 8). Con <paramref name="onlyLaboratoryNetwork"/>, además,
    /// sólo a la red del laboratorio: lo guardado como propio no sale afuera aunque el DNS cambie (V1, fase 1588).
    /// </summary>
    public static SocketsHttpHandler GuardedHandler(bool onlyLaboratoryNetwork = false) => new()
    {
        AllowAutoRedirect = false,
        UseProxy = false,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        ConnectCallback = async (context, cancellationToken) =>
        {
            var host = context.DnsEndPoint.Host;
            var addresses = IPAddress.TryParse(host, out var literal)
                ? [literal]
                : await Dns.GetHostAddressesAsync(host, cancellationToken).ConfigureAwait(false);

            if (addresses.Length == 0 || !addresses.All(ModelServerAddress.IsAllowed)
                || (onlyLaboratoryNetwork && !addresses.All(ModelServerAddress.IsLaboratoryNetwork)))
            {
                throw new HttpRequestException(HttpRequestError.ConnectionError, NotAllowed);
            }

            var socket = new Socket(addresses[0].AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };

            try
            {
                await socket.ConnectAsync(new IPEndPoint(addresses[0], context.DnsEndPoint.Port), cancellationToken).ConfigureAwait(false);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        },
    };

    private static HttpClient NewHttpClient(Uri endpoint, string? key, bool onlyLaboratoryNetwork = false)
    {
        var http = new HttpClient(GuardedHandler(onlyLaboratoryNetwork), disposeHandler: true) { BaseAddress = endpoint, Timeout = Timeout.InfiniteTimeSpan };

        if (!string.IsNullOrEmpty(key))
        {
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
        }

        return http;
    }

    private static long Elapsed(long started) => (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds;
}
