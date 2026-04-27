namespace CryptoBot.Persistence.Entities;

public sealed class ApiCredential
{
    public int Id { get; set; }

    public string Exchange { get; set; } = "Bybit";

    public string Label { get; set; } = "primary";

    public string EncryptedApiKey { get; set; } = string.Empty;

    public string EncryptedApiSecret { get; set; } = string.Empty;

    public bool IsTestnet { get; set; } = true;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? LastVerifiedUtc { get; set; }
}
