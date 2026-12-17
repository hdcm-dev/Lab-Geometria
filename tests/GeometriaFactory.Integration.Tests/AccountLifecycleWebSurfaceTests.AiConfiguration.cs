using System.Net;
using Xunit;

namespace GeometriaFactory.Integration.Tests;

/// <summary>
/// La superficie «Configuración de IA» (ADR-14016, C2), con el mismo armado que el panel de cuentas: las dos piezas
/// de verdad, el administrador que ingresa por la superficie pública y los formularios con su antifalsificación.
/// </summary>
public sealed partial class AccountLifecycleWebSurfaceTests
{
    private const string AiConfigurationRoute = "/configuracion-ia";

    [Fact]
    public async Task TheAiConfigurationIsTheThirdDestinationAndTheLaboratoryStartsWithoutAi()
    {
        await ConfigureAdministratorAsync();
        var mark = await SignInAsAdministratorAsync();

        using var page = await GetAsync(AiConfigurationRoute, mark);
        var html = Read(await page.Content.ReadAsStringAsync());
        Trace("configuración de IA recién desplegada", page);

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("Sin configurar", html, StringComparison.Ordinal);
        Assert.Contains("Recomendado: «Generales del laboratorio»", html, StringComparison.Ordinal);
        Assert.Contains("Todavía no hay cambios.", html, StringComparison.Ordinal);

        // Sin nada guardado, no hay nada que encender ni que verificar (wireframe §2.1).
        Assert.DoesNotContain(">Encender la IA<", html, StringComparison.Ordinal);
        Assert.DoesNotContain(">Verificar conexión<", html, StringComparison.Ordinal);

        // Tercer destino: entre «Cuentas» y «Mi contraseña».
        var accounts = html.IndexOf("href=\"/cuentas\"", StringComparison.Ordinal);
        var ai = html.IndexOf("href=\"/configuracion-ia\"", StringComparison.Ordinal);
        var own = html.IndexOf("href=\"/mi-contrasena?papel=administrador\"", StringComparison.Ordinal);
        Assert.True(accounts >= 0 && accounts < ai && ai < own, $"orden de la barra: {accounts}, {ai}, {own}");
    }

    [Fact]
    public async Task TheServerKeyIsWrittenOnceAndNeverComesBackToTheBrowser()
    {
        const string ServerKey = "clave-del-servidor-que-no-vuelve";

        await ConfigureAdministratorAsync();
        var mark = await SignInAsAdministratorAsync();

        using var page = await GetAsync(AiConfigurationRoute, mark);
        var html = Read(await page.Content.ReadAsStringAsync());

        using var saved = await PostPanelAsync(page, html, mark, AiConfigurationRoute, "ai-server", new Dictionary<string, string>
        {
            ["Server.TipoDeServidor"] = "Ollama",
            ["Server.Direccion"] = "http://10.20.30.40:11434",
            ["Server.Clave"] = ServerKey,
        });
        var savedHtml = Read(await saved.Content.ReadAsStringAsync());
        Trace("servidor guardado con clave", saved);

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Contains("Servidor guardado. Rige desde el próximo pedido, sin reiniciar nada.", savedHtml, StringComparison.Ordinal);
        Assert.Contains("Clave cargada el", savedHtml, StringComparison.Ordinal);
        Assert.Contains("Falta elegir el modelo.", savedHtml, StringComparison.Ordinal);

        using var again = await GetAsync(AiConfigurationRoute, mark);
        var againHtml = Read(await again.Content.ReadAsStringAsync());

        // Ni en la respuesta del guardado, ni en la siguiente, ni en «Cambios recientes».
        Assert.DoesNotContain(ServerKey, savedHtml, StringComparison.Ordinal);
        Assert.DoesNotContain(ServerKey, againHtml, StringComparison.Ordinal);
        Assert.Contains("Se cargó una clave del servidor", againHtml, StringComparison.Ordinal);
    }
}
