namespace CryptoBot.Persistence.Entities;

public sealed class BotConfig
{
    public int Id { get; set; }

    public bool IsRunning { get; set; }

    public string Mode { get; set; } = "Practice";

    public int PollIntervalMs { get; set; } = 5000;

    public string WatchedSymbolsJson { get; set; } = "[]";

    public string DefaultSymbol { get; set; } = "BTCUSDT";

    public decimal MaxOrderNotional { get; set; } = 100m;

    public DateTimeOffset UpdatedUtc { get; set; } = DateTimeOffset.UtcNow;
}
