namespace CryptoBot.Persistence.Entities;

public sealed class StrategyConfig
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool Enabled { get; set; }

    public string ParametersJson { get; set; } = "{}";

    public DateTimeOffset? LastEvaluatedUtc { get; set; }

    public string? LastSignal { get; set; }

    public DateTimeOffset UpdatedUtc { get; set; } = DateTimeOffset.UtcNow;
}
