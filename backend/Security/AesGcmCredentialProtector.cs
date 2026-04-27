using System.Security.Cryptography;
using System.Text;
using CryptoBot.Configuration;
using Microsoft.Extensions.Options;

namespace CryptoBot.Security;

public sealed class AesGcmCredentialProtector : ICredentialProtector
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int KeySize = 32;

    private readonly IOptionsMonitor<EncryptionOptions> _options;
    private byte[]? _key;

    public AesGcmCredentialProtector(IOptionsMonitor<EncryptionOptions> options)
    {
        _options = options;
    }

    private byte[] Key()
    {
        if (_key is not null) return _key;
        var rawKey = _options.CurrentValue.MasterKey;
        if (string.IsNullOrWhiteSpace(rawKey))
        {
            throw new InvalidOperationException(
                "Encryption:MasterKey is not configured. Set a base64-encoded 32-byte key in appsettings.Local.json or env CRYPTOBOT_MASTER_KEY (Encryption__MasterKey).");
        }
        byte[] bytes;
        try { bytes = Convert.FromBase64String(rawKey); }
        catch (FormatException ex) { throw new InvalidOperationException("Encryption:MasterKey must be valid base64.", ex); }
        if (bytes.Length != KeySize)
        {
            throw new InvalidOperationException($"Encryption:MasterKey must decode to {KeySize} bytes (got {bytes.Length}).");
        }
        _key = bytes;
        return _key;
    }

    public string Protect(string plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);

        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var ciphertext = new byte[plaintextBytes.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(Key(), TagSize);
        aes.Encrypt(nonce, plaintextBytes, ciphertext, tag);

        var output = new byte[NonceSize + ciphertext.Length + TagSize];
        Buffer.BlockCopy(nonce, 0, output, 0, NonceSize);
        Buffer.BlockCopy(ciphertext, 0, output, NonceSize, ciphertext.Length);
        Buffer.BlockCopy(tag, 0, output, NonceSize + ciphertext.Length, TagSize);
        return Convert.ToBase64String(output);
    }

    public string Unprotect(string ciphertext)
    {
        ArgumentNullException.ThrowIfNull(ciphertext);

        var input = Convert.FromBase64String(ciphertext);
        if (input.Length < NonceSize + TagSize)
        {
            throw new CryptographicException("Ciphertext is too short.");
        }

        var nonce = new byte[NonceSize];
        var tag = new byte[TagSize];
        var cipherLen = input.Length - NonceSize - TagSize;
        var cipher = new byte[cipherLen];

        Buffer.BlockCopy(input, 0, nonce, 0, NonceSize);
        Buffer.BlockCopy(input, NonceSize, cipher, 0, cipherLen);
        Buffer.BlockCopy(input, NonceSize + cipherLen, tag, 0, TagSize);

        var plaintext = new byte[cipherLen];
        using var aes = new AesGcm(Key(), TagSize);
        aes.Decrypt(nonce, cipher, tag, plaintext);
        return Encoding.UTF8.GetString(plaintext);
    }
}
