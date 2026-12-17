using GeometriaFactory.Contracts.Ai;
using GeometriaFactory.Web.Integration;

namespace GeometriaFactory.Web.Services;

/// <summary>
/// Qué funciones de IA ofrece el laboratorio, leído del servicio de datos **una vez por pedido de página**.
/// </summary>
/// <remarks>
/// REEMPLAZA A `AI:HintsEnabled` Y `AI:ConceptsEnabled` DE ESTA PIEZA (ADR-14016, condición 3: el entorno
/// deja de configurar la IA). Lo decide el administrador en la configuración de IA y rige desde el pedido
/// siguiente, sin reiniciar ninguna de las dos piezas.
///
/// ES DE ALCANCE DE PEDIDO, y por eso la pantalla de envío, la vista del trabajo y el asistente de conceptos
/// comparten una sola lectura aunque los tres se dibujen en la misma respuesta.
///
/// SI EL SERVICIO NO CONTESTA, NO SE OFRECE NADA: es lo mismo que el laboratorio hace sin modelo, y la
/// pantalla queda como antes de la capa de IA. El aviso de caída del armazón ya dice lo que pasa.
/// </remarks>
public sealed class AiFeatures(DataServiceClient dataService)
{
    private static readonly AiFeaturesView NoneOffered = new(Pistas: false, Conceptos: false);

    private Task<AiFeaturesView>? _read;

    public Task<AiFeaturesView> ReadAsync() => _read ??= LoadAsync();

    private async Task<AiFeaturesView> LoadAsync()
    {
        var outcome = await dataService.GetAiFeaturesAsync().ConfigureAwait(false);
        return outcome.Succeeded ? outcome.Value! : NoneOffered;
    }
}
