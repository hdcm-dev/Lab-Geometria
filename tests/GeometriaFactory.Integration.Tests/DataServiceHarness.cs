using System.Globalization;
using GeometriaFactory.Api.Composition;
using GeometriaFactory.Infrastructure.AI.Configuration;
using GeometriaFactory.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GeometriaFactory.Integration.Tests;

/// <summary>
/// Levanta la pieza de datos DE VERDAD, en memoria, sobre un almacén propio de cada prueba.
/// </summary>
/// <remarks>
/// NO SE REEMPLAZA NINGÚN SERVICIO. El repositorio es el de EF Core, el reloj es el del sistema,
/// la derivación es PBKDF2 y la guardia del acceso firmado es la del producto: lo que se
/// verifica es el cableado que `CompositionRoot` arma, y sustituir cualquiera de esas piezas
/// dejaría de verificarlo.
///
/// LO ÚNICO QUE CAMBIA ES CONFIGURACIÓN, y son las tres cosas que por diseño LLEGAN por
/// configuración: la cadena de conexión, la clave de firma —que «se recibe y no se busca»— y el
/// coste de la derivación. El coste baja a una iteración porque la batería ejercita el camino,
/// no la resistencia del parámetro: la resistencia es una medición y vive en otro lado.
///
/// POR QUÉ EL PUNTO DE ENTRADA SE NOMBRA CON `TwoPhaseStartup` Y NO CON `Program`. Las dos
/// piezas desplegables tienen su propio `Program` en el espacio de nombres global, y esta
/// batería referencia a las dos: nombrar `Program` sería ambiguo. Lo que el andamiaje necesita
/// es un tipo CUALQUIERA del ensamblado de arranque, y se elige el que hace de arranque.
///
/// EL ALMACÉN ES UN ARCHIVO Y NO MEMORIA, y es deliberado: el segundo criterio de transición de
/// la etapa `c` exige que el cambio **persista entre reinicios**, y un almacén en memoria no
/// sobrevive al reinicio por definición, con lo cual la prueba no probaría nada.
///
/// ADMITE CONFIGURACIÓN ADICIONAL, Y NADA MÁS. Las llaves que una batería pase por el constructor
/// se aplican después de las tres de arriba, por el mismo camino por el que llegan en el despliegue:
/// es lo que le permite a `RateLimitingTests` declarar una red de proxy conocida o un umbral en cero
/// sin sustituir ningún servicio. No es `sealed` por el mismo motivo: esa batería necesita simular
/// la dirección del zócalo, que el servidor en memoria no tiene, y lo hace derivando de acá.
/// </remarks>
public class DataServiceHarness : WebApplicationFactory<TwoPhaseStartup>
{
    /// <summary>Clave de firma de prueba. No es la de ningún entorno: llega por configuración, como la real.</summary>
    public const string SigningKey = "clave-de-firma-solo-para-la-bateria-de-pruebas-32+";

    private readonly string _storePath;
    private readonly IReadOnlyDictionary<string, string?> _settings;

    private readonly AiConfigurationRow? _aiSeed;

    /// <param name="seedAi">
    /// <c>true</c> (por omisión): las llaves <c>AI:*</c> de <paramref name="settings"/> NO van a la configuración
    /// sino a la fila de la base, que es donde vive la IA desde `ADR-14016` («las pruebas siembran la fila»).
    /// <c>false</c>: van a la configuración tal cual, para probar que se ignoran.
    /// </param>
    public DataServiceHarness(string storePath, IReadOnlyDictionary<string, string?>? settings = null, bool seedAi = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storePath);
        _storePath = storePath;
        settings ??= new Dictionary<string, string?>();
        _aiSeed = seedAi ? SeedOf(settings) : null;
        _settings = seedAi
            ? settings.Where(pair => !pair.Key.StartsWith("AI:", StringComparison.OrdinalIgnoreCase)).ToDictionary()
            : settings;
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        if (_aiSeed is not null)
        {
            using (var scope = host.Services.CreateScope())
            {
                var store = scope.ServiceProvider.GetRequiredService<GeometriaFactoryDbContext>();
                store.AiConfiguration.RemoveRange(store.AiConfiguration);
                store.AiConfiguration.Add(_aiSeed);
                store.SaveChanges();
            }

            host.Services.GetRequiredService<AiRuntime>().ReloadAsync().GetAwaiter().GetResult();
        }

        return host;
    }

    /// <summary>La fila que equivale a las llaves <c>AI:*</c> que usaban las pruebas antes de `ADR-14016`.</summary>
    private static AiConfigurationRow? SeedOf(IReadOnlyDictionary<string, string?> settings)
    {
        string? Get(string key) => settings.TryGetValue("AI:" + key, out var value) ? value : null;
        bool On(string key) => string.Equals(Get(key), "true", StringComparison.OrdinalIgnoreCase);

        if (!settings.Keys.Any(key => key.StartsWith("AI:", StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        var endpoint = Get("Endpoint") ?? string.Empty;
        var model = Get("Model") ?? string.Empty;
        var hasModel = endpoint.Length > 0 && model.Length > 0;

        return new AiConfigurationRow
        {
            Endpoint = endpoint,
            Model = model,
            Location = ServerLocation.RedDelLaboratorio,
            Enabled = hasModel,
            Hints = !On("HintsEnabled") ? HintsMode.NoSeOfrecen : hasModel ? HintsMode.RedactadasPorIa : HintsMode.Generales,
            Concepts = On("ConceptsModelWriter") ? ConceptsMode.RedactaLaIa : On("ConceptsEnabled") ? ConceptsMode.Fichas : ConceptsMode.NoSeOfrece,
            TimeoutSeconds = double.TryParse(Get("TimeoutSeconds"), NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) ? seconds : 8,
            MaxObservations = int.TryParse(Get("MaxObservations"), CultureInfo.InvariantCulture, out var max) ? max : 5,
            KeepAlive = Get("KeepAlive") ?? "30m",
            UpdatedAt = DateTimeOffset.UtcNow,
        };
    }

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseSetting("ConnectionStrings:Store", $"Data Source={_storePath}");
        builder.UseSetting($"AccessToken:{nameof(SigningKey)}", SigningKey);
        builder.UseSetting("PasswordDerivation:Iterations", "1");

        foreach (var (key, value) in _settings)
        {
            builder.UseSetting(key, value);
        }
    }

    /// <summary>Una carpeta temporal propia, con un archivo de almacén que TODAVÍA NO EXISTE.</summary>
    public static string ReserveStorePath()
    {
        var directory = Path.Combine(Path.GetTempPath(), "gf-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, "geometriafactory.db");
    }

    public static void DiscardStore(string storePath)
    {
        var directory = Path.GetDirectoryName(storePath);
        if (directory is not null && Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
