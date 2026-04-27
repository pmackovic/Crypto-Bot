namespace CryptoBot.Exchange.Abstractions.Models;

public sealed record Kline(
    string Symbol,
    DateTimeOffset OpenTime,
    decimal Open,
    decimal High,
    decimal Low,
    decimal Close,
    decimal Volume,
    decimal Turnover);
