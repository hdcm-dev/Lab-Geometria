namespace GeometriaFactory.Contracts.Ai;

/// <summary>
/// La configuración de IA tal como la ve el administrador (`ADR-14016`). LA CLAVE NO VIAJA: sólo si hay una
/// cargada y desde cuándo.
/// </summary>
public sealed record AiConfigurationView(
    string Estado,
    string Pistas,
    string Conceptos,
    string TipoDeServidor,
    string? Direccion,
    string? DondeCorre,
    bool TieneClave,
    DateTimeOffset? ClaveCargadaEl,
    bool LlaveDelDespliegueDisponible,
    string? Modelo,
    double TiempoSegundos,
    int MaxObservaciones,
    string Permanencia,
    AiCheckView? Conexion,
    AiCheckView? VerificacionDelModelo,
    AiFailureView? UltimaFalla,
    IReadOnlyList<string> VariablesIgnoradas,
    IReadOnlyList<AiChangeView> CambiosRecientes);

/// <summary>El resultado guardado de una verificación.</summary>
public sealed record AiCheckView(DateTimeOffset Cuando, string Resultado);

/// <summary>La última falla del modelo desde el último pedido bueno.</summary>
public sealed record AiFailureView(DateTimeOffset Cuando, string Tipo, long Veces);

/// <summary>Un renglón de «Cambios recientes».</summary>
public sealed record AiChangeView(DateTimeOffset Cuando, string Campo, string? Antes, string? Despues);

/// <summary>«Guardar las funciones». La confirmación hace falta si algo empieza a salir a un servicio externo.</summary>
public sealed record AiFunctionsRequest(string Pistas, string Conceptos, bool ConfirmoServicioExterno = false);

/// <summary>
/// «Guardar el servidor». <see cref="Clave"/> vacía deja la guardada; <see cref="QuitarClave"/> la borra.
/// Cambiar el tipo o la dirección borra la clave guardada.
/// </summary>
public sealed record AiServerRequest(string TipoDeServidor, string Direccion, string? Clave = null, bool QuitarClave = false);

/// <summary>«Modelo y límites». Lo que no viene queda como estaba.</summary>
public sealed record AiModelRequest(string Modelo, double? TiempoSegundos = null, int? MaxObservaciones = null, string? Permanencia = null);

/// <summary>El interruptor: apaga y enciende sin perder la configuración.</summary>
public sealed record AiSwitchRequest(bool Encendida, bool ConfirmoServicioExterno = false);

/// <summary>«Verificar conexión»: el resultado y los modelos que ofrece el servidor guardado.</summary>
public sealed record AiConnectionCheckResponse(string Resultado, IReadOnlyList<string> Modelos, long Milisegundos);

/// <summary>«Verificar modelo»: el modelo guardado contestó o no, y en cuánto.</summary>
public sealed record AiModelCheckResponse(string Resultado, long Milisegundos);

/// <summary>Lo que la Web necesita para dibujar: qué funciones se ofrecen. Sin dirección, modelo ni clave.</summary>
public sealed record AiFeaturesView(bool Pistas, bool Conceptos);
