namespace CryptoBot.Strategies;

/// <summary>
/// Describes a single tunable setting a strategy exposes, so the UI can render a
/// friendly labelled input (with sensible bounds) instead of asking the user to edit raw JSON.
/// </summary>
public sealed record StrategyParameterInfo(
    string Key,
    string Label,
    string Help,
    decimal Default,
    decimal Min,
    decimal Max,
    decimal Step,
    string Unit);
