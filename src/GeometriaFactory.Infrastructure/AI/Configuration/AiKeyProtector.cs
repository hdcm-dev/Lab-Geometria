using System.Security.Cryptography;
using System.Text;

namespace GeometriaFactory.Infrastructure.AI.Configuration;

/// <summary>
/// La sección <c>AiSecrets</c>: la llave con que se cifra la clave del servidor de modelos (`ADR-14016`,
/// condición 7). Se fija al desplegar, como la base y el administrador, y es distinta de la de firma.
/// </summary>
/// <remarks>
/// ROTACIÓN: se pone la llave nueva en <see cref="EncryptionKey"/> y la anterior en
/// <see cref="PreviousEncryptionKey"/>. Al arrancar, el servicio recifra la clave guardada con la nueva;
/// en el despliegue siguiente la anterior se quita.
/// </remarks>
public sealed class AiSecretOptions
{
    public const string SectionName = "AiSecrets";

    /// <summary>Largo mínimo de la llave, en bytes: el mismo piso que la de firma.</summary>
    public const int MinimumKeySizeInBytes = 32;

    public string EncryptionKey { get; set; } = string.Empty;

    public string PreviousEncryptionKey { get; set; } = string.Empty;
}

/// <summary>Cifra y descifra la clave del servidor de modelos con AES-GCM (`ADR-14016`, condición 7).</summary>
public sealed class AiKeyProtector
{
    private const int NonceSize = 12;
    private const int TagSize = 16;

    // LA FILA ES EL DATO ASOCIADO: un texto cifrado copiado a otra columna no se descifra.
    private static readonly byte[] AssociatedData = "GeometriaFactory/ConfiguracionDeIa/Clave"u8.ToArray();
    private static readonly byte[] DerivationInfo = "GeometriaFactory/ai-secrets/v1"u8.ToArray();

    private readonly byte[]? _current;
    private readonly byte[]? _previous;

    public AiKeyProtector(AiSecretOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _current = Derive(options.EncryptionKey);
        _previous = Derive(options.PreviousEncryptionKey);
        CurrentFingerprint = _current is null ? null : FingerprintOf(_current);
    }

    /// <summary>Si el despliegue fijó una llave utilizable. Sin ella se puede usar un servidor sin clave.</summary>
    public bool IsAvailable => _current is not null;

    public string? CurrentFingerprint { get; }

    public (string Cipher, string Fingerprint) Protect(string plain)
    {
        ArgumentException.ThrowIfNullOrEmpty(plain);

        if (_current is null)
        {
            throw new InvalidOperationException($"Falta '{AiSecretOptions.SectionName}:{nameof(AiSecretOptions.EncryptionKey)}'.");
        }

        var plainBytes = Encoding.UTF8.GetBytes(plain);
        var output = new byte[NonceSize + TagSize + plainBytes.Length];
        var nonce = output.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(_current, TagSize);
        aes.Encrypt(nonce, plainBytes, output.AsSpan(NonceSize + TagSize), output.AsSpan(NonceSize, TagSize), AssociatedData);
        CryptographicOperations.ZeroMemory(plainBytes);

        return (Convert.ToBase64String(output), CurrentFingerprint!);
    }

    /// <summary>La clave en claro, o <c>null</c> si ninguna llave del despliegue la abre.</summary>
    public string? TryUnprotect(string? cipher, string? fingerprint)
    {
        if (string.IsNullOrEmpty(cipher))
        {
            return null;
        }

        var key = fingerprint is not null && _previous is not null && fingerprint == FingerprintOf(_previous) ? _previous : _current;

        if (key is null)
        {
            return null;
        }

        try
        {
            var input = Convert.FromBase64String(cipher);

            if (input.Length < NonceSize + TagSize)
            {
                return null;
            }

            var plain = new byte[input.Length - NonceSize - TagSize];
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(input.AsSpan(0, NonceSize), input.AsSpan(NonceSize + TagSize), input.AsSpan(NonceSize, TagSize), plain, AssociatedData);
            return Encoding.UTF8.GetString(plain);
        }
        catch (Exception exception) when (exception is CryptographicException or FormatException)
        {
            return null;
        }
    }

    /// <summary>Si la clave guardada se cifró con otra llave que la vigente.</summary>
    public bool NeedsRotation(string? fingerprint) =>
        fingerprint is not null && CurrentFingerprint is not null && fingerprint != CurrentFingerprint;

    private static byte[]? Derive(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || Encoding.UTF8.GetByteCount(text.Trim()) < AiSecretOptions.MinimumKeySizeInBytes)
        {
            return null;
        }

        return HKDF.DeriveKey(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(text.Trim()), 32, salt: null, info: DerivationInfo);
    }

    private static string FingerprintOf(byte[] key) => Convert.ToHexString(SHA256.HashData(key))[..16];
}
