using CryptoBot.Strategies;

namespace CryptoBot.Contracts;

public sealed record StrategyView(
    string Name,
    string Title,
    string Description,
    bool Enabled,
    string ParametersJson,
    IReadOnlyList<StrategyParameterInfo> Parameters,
    DateTimeOffset? LastEvaluatedUtc,
    string? LastSignal);

public sealed record UpdateStrategyRequest(
    bool? Enabled,
    string? ParametersJson);
