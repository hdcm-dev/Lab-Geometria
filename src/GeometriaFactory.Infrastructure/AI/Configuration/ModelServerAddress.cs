using System.Net;
using System.Net.Sockets;

namespace GeometriaFactory.Infrastructure.AI.Configuration;

/// <summary>Lo que se dice de una dirección de servidor de modelos (`ADR-14016`, condición 8).</summary>
public enum AddressVerdict
{
    Valida = 1,
    SinForma = 2,
    ConUsuarioORuta = 3,
    NoPermitida = 4,
    NoResuelve = 5,
}

/// <summary>
/// A DÓNDE SE PUEDE APUNTAR (`ADR-14016`, condición 8). Se admiten las redes privadas (caso 2 del PO) y
/// los servicios externos (caso 1). Se rechazan el bucle local —desde el contenedor es el propio
/// contenedor—, el enlace local (donde viven los servicios de metadatos de las nubes), lo no especificado
/// y la difusión.
/// </summary>
public static class ModelServerAddress
{
    /// <summary>La forma: http o https, con servidor, sin usuario, sin ruta, sin consulta. La ruta la pone el laboratorio.</summary>
    public static AddressVerdict CheckForm(string? text, out Uri? normalized)
    {
        normalized = null;

        if (!Uri.TryCreate(text?.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrEmpty(uri.Host))
        {
            return AddressVerdict.SinForma;
        }

        if (uri.UserInfo.Length > 0 || uri.AbsolutePath != "/" || uri.Query.Length > 0 || uri.Fragment.Length > 0)
        {
            return AddressVerdict.ConUsuarioORuta;
        }

        if (string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase)
            || uri.Host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)
            || (IPAddress.TryParse(uri.DnsSafeHost, out var literal) && !IsAllowed(literal)))
        {
            return AddressVerdict.NoPermitida;
        }

        normalized = new Uri(uri.GetLeftPart(UriPartial.Authority) + "/");
        return AddressVerdict.Valida;
    }

    /// <summary>
    /// Resuelve el nombre y dice dónde corre. Si alguna dirección resuelta no se admite, la dirección entera
    /// no se admite: un nombre que apunta a la vez afuera y al bucle local es el caso que la condición 8 cierra.
    /// </summary>
    public static async Task<(AddressVerdict Verdict, ServerLocation? Location)> LocateAsync(Uri uri, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(uri);
        IPAddress[] addresses;

        try
        {
            addresses = IPAddress.TryParse(uri.DnsSafeHost, out var literal)
                ? [literal]
                : await Dns.GetHostAddressesAsync(uri.DnsSafeHost, cancellationToken).ConfigureAwait(false);
        }
        catch (SocketException)
        {
            return (AddressVerdict.NoResuelve, null);
        }

        if (addresses.Length == 0)
        {
            return (AddressVerdict.NoResuelve, null);
        }

        if (!addresses.All(IsAllowed))
        {
            return (AddressVerdict.NoPermitida, null);
        }

        return (AddressVerdict.Valida, addresses.All(IsLaboratoryNetwork) ? ServerLocation.RedDelLaboratorio : ServerLocation.ServicioExterno);
    }

    public static bool IsAllowed(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any)
            || address.Equals(IPAddress.Broadcast) || address.Equals(IPAddress.IPv6None))
        {
            return false;
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            return !address.IsIPv6LinkLocal && !address.IsIPv6Multicast;
        }

        var bytes = address.GetAddressBytes();

        // 0.0.0.0/8, 169.254.0.0/16 (enlace local) y 224.0.0.0/4 (difusión).
        return bytes[0] != 0 && !(bytes[0] == 169 && bytes[1] == 254) && bytes[0] < 224;
    }

    /// <summary>Redes privadas y la de direcciones compartidas (100.64.0.0/10), donde corre el caso 2.</summary>
    public static bool IsLaboratoryNetwork(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            return (address.GetAddressBytes()[0] & 0xFE) == 0xFC;
        }

        var b = address.GetAddressBytes();

        return b[0] == 10
            || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
            || (b[0] == 192 && b[1] == 168)
            || (b[0] == 100 && b[1] >= 64 && b[1] <= 127);
    }
}
