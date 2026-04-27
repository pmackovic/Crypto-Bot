namespace CryptoBot.Exchange.Abstractions.Models;

public sealed record MarketSnapshot(
    string Symbol,
    Ticker Ticker,
    OrderBook? Book,
    IReadOnlyList<Kline> RecentKlines,
    DateTimeOffset TakenAt);
