using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GeometriaFactory.Api.Composition;
using GeometriaFactory.Contracts.Accounts;
using GeometriaFactory.Contracts.Ai;
using GeometriaFactory.Contracts.Service;
using GeometriaFactory.Infrastructure.AI;
using GeometriaFactory.Infrastructure.AI.Configuration;
using GeometriaFactory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GeometriaFactory.Integration.Tests.AI;

/// <summary>
/// `ADR-14016` y expediente 0006: la IA se configura desde el panel del administrador, se guarda en la base
/// con la clave cifrada y cambia sin reiniciar. Ningún pedido sale a la red: la fábrica de clientes es un doble.
/// </summary>
public sealed class AiConfigurationPanelTests : IDisposable
{
    private const string Route = "/v1/configuracion-ia";
    private const string AdministratorEmail = "docente@ej.test";
    private const string AdministratorPassword = "Clave-Del-Docente-2026";
    private const string DeploymentKey = "llave-del-despliegue-solo-para-las-pruebas-32+";
    private const string ServerKey = "clave-del-servidor-que-no-debe-verse";

    private readonly string _storePath = DataServiceHarness.ReserveStorePath();
    private readonly RecordingFactory _factory = new();

    public void Dispose() => DataServiceHarness.DiscardStore(_storePath);

    [Fact]
    public async Task SinFila_SinConfigurar_YSoloElAdministradorLaVe()
    {
        using var harness = Harness();
        using var client = harness.CreateClient();
        using var anonymous = await client.GetAsync(Route);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var view = await GetAsync(client, await AdministratorTokenAsync(client));

        Assert.Equal("SinConfigurar", view.Estado);
        Assert.Equal("NoSeOfrecen", view.Pistas);
        Assert.Null(view.Direccion);
        Assert.Equal(new AiFeaturesView(false, false), await client.GetFromJsonAsync<AiFeaturesView>("/v1/ia/funciones"));
    }

    /// <summary>Condición 2: la primera activación y el cambio de modelo rigen sin reiniciar.</summary>
    [Fact]
    public async Task PrimeraActivacionYCambioDeModelo_EnCaliente()
    {
        using var harness = Harness();
        using var client = harness.CreateClient();
        var token = await AdministratorTokenAsync(client);
        var runtime = harness.Services.GetRequiredService<AiRuntime>();

        await PutOkAsync(client, token, "/servidor", new AiServerRequest("Ollama", "http://10.20.30.40:11434"));
        await PutOkAsync(client, token, "/modelo", new AiModelRequest("modelo-a"));
        Assert.Null(runtime.Current.Client);

        var on = await PutOkAsync(client, token, "/interruptor", new AiSwitchRequest(true));
        Assert.Equal("Encendida", on.Estado);
        Assert.Equal("RedDelLaboratorio", on.DondeCorre);
        Assert.Equal(["modelo-a"], _factory.Models);
        var first = runtime.Current.Client;
        Assert.NotNull(first);

        await PutOkAsync(client, token, "/funciones", new AiFunctionsRequest("RedactadasPorIa", "Fichas"));
        Assert.Same(first, runtime.Current.Client);

        await PutOkAsync(client, token, "/modelo", new AiModelRequest("modelo-b"));
        Assert.Equal(["modelo-a", "modelo-b"], _factory.Models);
        Assert.NotSame(first, runtime.Current.Client);
        Assert.Same(runtime.Current.Client, runtime.Current.HintsClient);

        var off = await PutOkAsync(client, token, "/interruptor", new AiSwitchRequest(false));
        Assert.Equal("Apagada", off.Estado);
        Assert.Equal("modelo-b", off.Modelo);
        Assert.Null(runtime.Current.Client);
        Assert.Equal(new AiFeaturesView(true, true), await client.GetFromJsonAsync<AiFeaturesView>("/v1/ia/funciones"));
        Assert.Contains(off.CambiosRecientes, change => change is { Campo: "Modelo", Antes: "modelo-a", Despues: "modelo-b" });
    }

    /// <summary>Condición 7: la clave se guarda cifrada, no vuelve nunca y se borra si cambia el servidor.</summary>
    [Fact]
    public async Task Clave_CifradaSinVolver_YSeBorraAlCambiarDeServidor()
    {
        using var harness = Harness(DeploymentKey);
        using var client = harness.CreateClient();
        var token = await AdministratorTokenAsync(client);

        using var saved = await SendAsync(client, token, HttpMethod.Put, "/servidor", new AiServerRequest("Ollama", "http://10.20.30.40:11434", ServerKey));
        var raw = await saved.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.DoesNotContain(ServerKey, raw, StringComparison.Ordinal);

        using (var scope = harness.Services.CreateScope())
        {
            var row = await scope.ServiceProvider.GetRequiredService<GeometriaFactoryDbContext>().AiConfiguration.SingleAsync();
            Assert.NotNull(row.EncryptedKey);
            Assert.DoesNotContain(ServerKey, row.EncryptedKey, StringComparison.Ordinal);
            Assert.Equal(ServerKey, harness.Services.GetRequiredService<AiKeyProtector>().TryUnprotect(row.EncryptedKey, row.KeyFingerprint));
        }

        await PutOkAsync(client, token, "/modelo", new AiModelRequest("modelo-a"));
        await PutOkAsync(client, token, "/interruptor", new AiSwitchRequest(true));
        Assert.Equal(ServerKey, _factory.Keys.Single());

        var moved = await PutOkAsync(client, token, "/servidor", new AiServerRequest("Ollama", "http://10.20.30.41:11434"));
        Assert.False(moved.TieneClave);
        Assert.Null(_factory.Keys.Last());
        Assert.DoesNotContain(ServerKey, string.Concat(moved.CambiosRecientes.Select(change => change.Antes + change.Despues)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Clave_SinLlaveDelDespliegue_NoSeGuarda()
    {
        using var harness = Harness();
        using var client = harness.CreateClient();
        var token = await AdministratorTokenAsync(client);

        using var response = await SendAsync(client, token, HttpMethod.Put, "/servidor", new AiServerRequest("Ollama", "http://10.20.30.40:11434", ServerKey));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    /// <summary>Condición 8: el bucle local y el enlace local no se admiten; tampoco usuario ni ruta.</summary>
    [Theory]
    [InlineData("http://127.0.0.1:11434")]
    [InlineData("http://localhost:11434")]
    [InlineData("http://169.254.169.254")]
    [InlineData("http://[::1]:11434")]
    [InlineData("http://usuario@10.20.30.40:11434")]
    [InlineData("http://10.20.30.40:11434/api")]
    public async Task Direccion_NoAdmitida(string address)
    {
        using var harness = Harness();
        using var client = harness.CreateClient();
        var token = await AdministratorTokenAsync(client);

        using var response = await SendAsync(client, token, HttpMethod.Put, "/servidor", new AiServerRequest("Ollama", address));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Empty(_factory.Models);
    }

    /// <summary>Condición 5: pasar a un servicio externo apaga la IA y pide confirmar; la pregunta del alumno no sale.</summary>
    [Fact]
    public async Task ServicioExterno_ApagaYPideConfirmar()
    {
        using var harness = Harness();
        using var client = harness.CreateClient();
        var token = await AdministratorTokenAsync(client);
        await PutOkAsync(client, token, "/servidor", new AiServerRequest("Ollama", "http://10.20.30.40:11434"));
        await PutOkAsync(client, token, "/modelo", new AiModelRequest("modelo-a"));
        await PutOkAsync(client, token, "/interruptor", new AiSwitchRequest(true));
        await PutOkAsync(client, token, "/funciones", new AiFunctionsRequest("Generales", "RedactaLaIa"));

        var external = await PutOkAsync(client, token, "/servidor", new AiServerRequest("CompatibleConOpenAi", "https://203.0.113.10"));
        Assert.Equal("Apagada", external.Estado);
        Assert.Equal("ServicioExterno", external.DondeCorre);
        Assert.Equal("Fichas", external.Conceptos);

        using var unconfirmed = await SendAsync(client, token, HttpMethod.Put, "/interruptor", new AiSwitchRequest(true));
        Assert.Equal(HttpStatusCode.BadRequest, unconfirmed.StatusCode);

        using var concepts = await SendAsync(client, token, HttpMethod.Put, "/funciones", new AiFunctionsRequest("Generales", "RedactaLaIa"));
        Assert.Equal(HttpStatusCode.Conflict, concepts.StatusCode);

        Assert.Equal("Encendida", (await PutOkAsync(client, token, "/interruptor", new AiSwitchRequest(true, ConfirmoServicioExterno: true))).Estado);
    }

    /// <summary>La falla del modelo no rompe la consola: la pista sale de plantilla y el administrador lo ve.</summary>
    [Fact]
    public async Task FallaDelModelo_AvisaAlAdministrador()
    {
        _factory.Failing = true;
        using var harness = Harness();
        using var client = harness.CreateClient();
        var token = await AdministratorTokenAsync(client);
        await PutOkAsync(client, token, "/servidor", new AiServerRequest("Ollama", "http://10.20.30.40:11434"));
        await PutOkAsync(client, token, "/modelo", new AiModelRequest("modelo-a"));
        await PutOkAsync(client, token, "/interruptor", new AiSwitchRequest(true));
        await PutOkAsync(client, token, "/funciones", new AiFunctionsRequest("RedactadasPorIa", "Fichas"));

        using (var scope = harness.Services.CreateScope())
        {
            var result = await scope.ServiceProvider.GetRequiredService<GeometriaFactory.Application.Ports.IObservationHintWriter>().WriteAsync(
                new GeometriaFactory.Application.Ports.ObservationHintRequest(Domain.Values.FigureType.Cube, "Area", 36, GeometriaFactory.Application.Ports.DiscrepancyDirection.Below, 54));
            Assert.Equal(GeometriaFactory.Application.Ports.HintOrigin.Template, result.Hints.Origin);
        }

        var view = await GetAsync(client, token);
        Assert.Equal("ConFallas", view.Estado);
        Assert.Equal("sin-respuesta", view.UltimaFalla!.Tipo);
        Assert.Equal("degradada", (await client.GetFromJsonAsync<ServiceHealth>("/salud"))!.AssistantAi);
    }

    [Fact]
    public async Task Verificaciones_SobreLoGuardado()
    {
        using var harness = Harness();
        using var client = harness.CreateClient();
        var token = await AdministratorTokenAsync(client);

        using var early = await SendAsync(client, token, HttpMethod.Post, "/verificar-conexion", new { });
        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);

        await PutOkAsync(client, token, "/servidor", new AiServerRequest("Ollama", "http://10.20.30.40:11434"));
        using var connection = await SendAsync(client, token, HttpMethod.Post, "/verificar-conexion", new { });
        var listing = (await connection.Content.ReadFromJsonAsync<AiConnectionCheckResponse>())!;
        Assert.Equal("ok", listing.Resultado);
        Assert.Equal(["modelo-a", "modelo-b"], listing.Modelos);

        await PutOkAsync(client, token, "/modelo", new AiModelRequest("modelo-a"));
        using var model = await SendAsync(client, token, HttpMethod.Post, "/verificar-modelo", new { });
        Assert.Equal("ok", (await model.Content.ReadFromJsonAsync<AiModelCheckResponse>())!.Resultado);

        var view = await GetAsync(client, token);
        Assert.Equal("ok", view.Conexion!.Resultado);
        Assert.Equal("ok", view.VerificacionDelModelo!.Resultado);
    }

    private AiDataServiceHarness Harness(string? deploymentKey = null) =>
        new(_storePath, services => services.AddSingleton<IModelClientFactory>(_factory),
            settings: deploymentKey is null ? null : new Dictionary<string, string?> { ["AiSecrets:EncryptionKey"] = deploymentKey });

    private static async Task<AiConfigurationView> GetAsync(HttpClient client, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Route) { Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) } };
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AiConfigurationView>())!;
    }

    private static async Task<AiConfigurationView> PutOkAsync(HttpClient client, string token, string path, object body)
    {
        using var response = await SendAsync(client, token, HttpMethod.Put, path, body);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AiConfigurationView>())!;
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string token, HttpMethod method, string path, object body) =>
        client.SendAsync(new HttpRequestMessage(method, Route + path)
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) },
            Content = JsonContent.Create(body, body.GetType()),
        });

    private static async Task<string> AdministratorTokenAsync(HttpClient client)
    {
        using var setup = await client.PostAsJsonAsync("/v1/cuentas/administrador",
            new AdministratorSetupRequest(AdministratorEmail, "Ana", "Rossi", AdministratorPassword));
        Assert.Equal(HttpStatusCode.Created, setup.StatusCode);

        using var response = await client.PostAsJsonAsync("/v1/auth/token", new CredentialExchangeRequest(AdministratorEmail, AdministratorPassword));
        return (await response.Content.ReadFromJsonAsync<SessionResponse>())!.AccessToken;
    }

    /// <summary>La fábrica doble: anota qué modelo y qué clave pidió cada cliente, y nunca sale a la red.</summary>
    private sealed class RecordingFactory : IModelClientFactory
    {
        public List<string> Models { get; } = [];

        public List<string?> Keys { get; } = [];

        public bool Failing { get; set; }

        public IChatClient Create(ModelServerKind kind, Uri endpoint, string model, string? key, AiOptions options)
        {
            Models.Add(model);
            Keys.Add(key);
            return Failing
                ? FakeChatClient.Throwing()
                : FakeChatClient.Answering(FakeChatClient.ValidAnswer);
        }

        public Task<ModelListing> ListModelsAsync(ModelServerKind kind, Uri endpoint, string? key, CancellationToken cancellationToken) =>
            Task.FromResult(new ModelListing("ok", ["modelo-a", "modelo-b"], 1));
    }
}

/// <summary>`ADR-14016`, condición 7: AES-GCM con la llave del despliegue, y su rotación.</summary>
public sealed class AiKeyProtectorTests
{
    private const string Current = "llave-vigente-del-despliegue-para-pruebas-32+";
    private const string Previous = "llave-anterior-del-despliegue-para-pruebas-32+";

    [Fact]
    public void IdaYVuelta_YOtraLlaveNoAbre()
    {
        var protector = new AiKeyProtector(new AiSecretOptions { EncryptionKey = Current });
        var (cipher, fingerprint) = protector.Protect("secreto");

        Assert.Equal("secreto", protector.TryUnprotect(cipher, fingerprint));
        Assert.Null(new AiKeyProtector(new AiSecretOptions { EncryptionKey = Previous }).TryUnprotect(cipher, fingerprint));
        Assert.NotEqual(cipher, protector.Protect("secreto").Cipher);
    }

    [Fact]
    public void Rotacion_LaAnteriorAbreYPideRecifrar()
    {
        var (cipher, fingerprint) = new AiKeyProtector(new AiSecretOptions { EncryptionKey = Previous }).Protect("secreto");
        var rotated = new AiKeyProtector(new AiSecretOptions { EncryptionKey = Current, PreviousEncryptionKey = Previous });

        Assert.True(rotated.NeedsRotation(fingerprint));
        Assert.Equal("secreto", rotated.TryUnprotect(cipher, fingerprint));
    }

    [Fact]
    public void LlaveCorta_NoSeUsa()
    {
        Assert.False(new AiKeyProtector(new AiSecretOptions { EncryptionKey = "corta" }).IsAvailable);
    }
}
