using GeometriaFactory.Api.Composition;
using Xunit;

namespace GeometriaFactory.Integration.Tests.AI;

/// <summary>
/// V1 del panel de IA (fase 1588, refutación): un servidor guardado como de la red del laboratorio no recibe pedidos si al
/// conectar resuelve fuera de esa red, aunque la dirección sea admitida (no es bucle local ni enlace local). Así un cambio
/// de DNS después de guardar no manda datos a un servicio externo sin la confirmación del administrador.
/// </summary>
public sealed class GuardedHandlerTests
{
    [Fact]
    public async Task Lo_guardado_como_propio_no_sale_a_una_direccion_fuera_de_la_red_del_laboratorio()
    {
        using var http = new HttpClient(ModelClientFactory.GuardedHandler(onlyLaboratoryNetwork: true)) { Timeout = TimeSpan.FromSeconds(5) };

        var e = await Assert.ThrowsAsync<HttpRequestException>(() => http.GetAsync(new Uri("http://203.0.113.10:11434/api/tags")));

        Assert.Contains(ModelClientFactory.NotAllowed, e.ToString(), StringComparison.Ordinal);
    }
}
