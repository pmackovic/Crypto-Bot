namespace CryptoBot.Exchange.Abstractions.Models;

public sealed record Ticker(
    string Symbol,
    decimal LastPrice,
    decimal? BidPrice,
    decimal? AskPrice,
    decimal? High24h,
    decimal? Low24h,
    decimal? Volume24h,
    decimal? Turnover24h,
    decimal? PriceChangePercent24h,
    DateTimeOffset Timestamp);
