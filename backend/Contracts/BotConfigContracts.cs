namespace CryptoBot.Contracts;

public sealed record BotConfigDto(
    bool IsRunning,
    string Mode,
    int PollIntervalMs,
    IReadOnlyList<string> WatchedSymbols,
    string DefaultSymbol,
    decimal MaxOrderNotional);

public sealed record UpdateBotConfigRequest(
    bool? IsRunning,
    int? PollIntervalMs,
    IReadOnlyList<string>? WatchedSymbols,
    string? DefaultSymbol,
    decimal? MaxOrderNotional);
