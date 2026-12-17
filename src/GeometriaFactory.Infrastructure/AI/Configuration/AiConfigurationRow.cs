namespace GeometriaFactory.Infrastructure.AI.Configuration;

/// <summary>Tipo de servidor de modelos (`ADR-14016`, condición 5).</summary>
public enum ModelServerKind
{
    Ollama = 1,
    CompatibleConOpenAi = 2,
}

/// <summary>Cómo se ofrecen las pistas (bloque «Funciones» de `Wireframes-Configuracion-De-IA.md`).</summary>
public enum HintsMode
{
    NoSeOfrecen = 0,
    Generales = 1,
    RedactadasPorIa = 2,
}

/// <summary>Cómo contesta el asistente de conceptos (mismo bloque).</summary>
public enum ConceptsMode
{
    NoSeOfrece = 0,
    Fichas = 1,
    RedactaLaIa = 2,
}

/// <summary>Dónde corre el servidor guardado, según a qué resuelve su dirección (condición 8).</summary>
public enum ServerLocation
{
    RedDelLaboratorio = 1,
    ServicioExterno = 2,
}

/// <summary>
/// LA CONFIGURACIÓN DE IA ES UNA FILA DE LA BASE (`ADR-14016`, condición 1). Sin fila el laboratorio
/// está «Sin configurar». La edita sólo el panel del administrador y ningún cambio pide reiniciar.
/// </summary>
public sealed class AiConfigurationRow
{
    public const int SingleId = 1;

    public int Id { get; set; } = SingleId;

    public ModelServerKind ServerKind { get; set; } = ModelServerKind.Ollama;

    public string Endpoint { get; set; } = string.Empty;

    public ServerLocation? Location { get; set; }

    /// <summary>La clave del servidor cifrada con la llave del despliegue (condición 7). Nunca en claro.</summary>
    public string? EncryptedKey { get; set; }

    /// <summary>Huella de la llave con que se cifró: dice si hay que recifrar tras una rotación.</summary>
    public string? KeyFingerprint { get; set; }

    public DateTimeOffset? KeySavedAt { get; set; }

    public string Model { get; set; } = string.Empty;

    public bool Enabled { get; set; }

    public HintsMode Hints { get; set; }

    public ConceptsMode Concepts { get; set; }

    public double TimeoutSeconds { get; set; } = AiOptions.DefaultTimeoutSeconds;

    public int MaxObservations { get; set; } = 5;

    public string KeepAlive { get; set; } = AiOptions.DefaultKeepAlive;

    public DateTimeOffset? ConnectionCheckedAt { get; set; }

    public string? ConnectionResult { get; set; }

    public DateTimeOffset? ModelCheckedAt { get; set; }

    public string? ModelResult { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>
/// Un cambio de la configuración de IA (condición 9): quién, cuándo, el valor anterior y el nuevo.
/// LA CLAVE NO SE ANOTA: su renglón dice «cargada» o «quitada».
/// </summary>
public sealed class AiConfigurationChangeRow
{
    public long Id { get; set; }

    public DateTimeOffset At { get; set; }

    public Guid? AccountId { get; set; }

    public string Field { get; set; } = string.Empty;

    public string? Before { get; set; }

    public string? After { get; set; }
}
