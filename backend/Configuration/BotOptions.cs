namespace CryptoBot.Configuration;

public sealed class BotOptions
{
    public const string SectionName = "Bot";

    public int DefaultPollIntervalMs { get; set; } = 5000;

    public List<string> DefaultWatchedSymbols { get; set; } = new();
}
