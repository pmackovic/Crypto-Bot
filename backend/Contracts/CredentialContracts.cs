namespace CryptoBot.Contracts;

public sealed record SaveCredentialRequest(
    string Exchange,
    string Label,
    string ApiKey,
    string ApiSecret,
    bool IsTestnet);

public sealed record CredentialView(
    int Id,
    string Exchange,
    string Label,
    bool IsTestnet,
    bool IsActive,
    DateTimeOffset CreatedUtc,
    DateTimeOffset? LastVerifiedUtc);
