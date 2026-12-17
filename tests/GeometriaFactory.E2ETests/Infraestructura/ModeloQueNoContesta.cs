using System.Linq;
using System.Net;
using System.Net.Sockets;

namespace GeometriaFactory.E2ETests;

/// <summary>
/// Un servidor de modelos de mentira que acepta la conexión y no contesta nunca (G1 de la mesa UX
/// del 2026-11-03). Sólo existe en el banco local, sobre el bucle local.
/// </summary>
/// <remarks>
/// NO RESPONDE NI CIERRA: retiene cada conexión hasta que el banco baja. Es la forma más dura de
/// «el modelo tarda»: el servicio de datos tiene que cortar por su propio tope y devolver la pista
/// general del laboratorio (REQ-IA-07). La precarga del servicio también queda colgada acá, y está
/// bien: corre en segundo plano y no bloquea el arranque (REQ-IA-17).
/// </remarks>
public static class ModeloQueNoContesta
{
    private static TcpListener? _escucha;
    private static readonly List<TcpClient> Retenidas = [];

    /// <summary>Levanta el servidor y devuelve su dirección.</summary>
    /// <remarks>
    /// DESDE `ADR-14016` LA IA SE CONFIGURA EN EL PANEL Y LA GUARDA NO ADMITE EL BUCLE LOCAL (condición 8). Por eso
    /// escucha en todas las interfaces y anuncia una IPv4 privada de la máquina, que la guarda clasifica como red
    /// del laboratorio (V1, fase 1588). Sin ninguna, falla nombrando el motivo en lugar de dejar la pista sin probar.
    /// </remarks>
    public static string Levantar()
    {
        var direccion = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up
                && n.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses).Select(a => a.Address)
            .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && EsPrivada(a))
            ?? throw new InvalidOperationException(
                "El modelo que no contesta necesita una IPv4 privada en la máquina: la guarda de la IA no admite el bucle local.");
        _escucha = new TcpListener(IPAddress.Any, 0);
        _escucha.Start();
        var puerto = ((IPEndPoint)_escucha.LocalEndpoint).Port;
        _ = AceptarAsync(_escucha);
        return $"http://{direccion}:{puerto}";
    }

    private static bool EsPrivada(IPAddress a)
    {
        var b = a.GetAddressBytes();
        return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
    }

    public static void Bajar()
    {
        _escucha?.Stop();
        _escucha = null;

        lock (Retenidas)
        {
            foreach (var conexion in Retenidas)
            {
                conexion.Dispose();
            }

            Retenidas.Clear();
        }
    }

    private static async Task AceptarAsync(TcpListener escucha)
    {
        try
        {
            while (true)
            {
                var conexion = await escucha.AcceptTcpClientAsync();
                lock (Retenidas)
                {
                    Retenidas.Add(conexion);
                }
            }
        }
        catch (Exception falla) when (falla is ObjectDisposedException or SocketException or InvalidOperationException)
        {
            // El banco bajó.
        }
    }
}
