namespace CryptoBot.Contracts;

public sealed record StrategyView(
    string Name,
    bool Enabled,
    string ParametersJson,
    DateTimeOffset? LastEvaluatedUtc,
    string? LastSignal);

public sealed record UpdateStrategyRequest(
    bool? Enabled,
    string? ParametersJson);
