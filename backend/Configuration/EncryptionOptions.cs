namespace CryptoBot.Configuration;

public sealed class EncryptionOptions
{
    public const string SectionName = "Encryption";

    public string Provider { get; set; } = "Aes";

    public string? MasterKey { get; set; }
}
