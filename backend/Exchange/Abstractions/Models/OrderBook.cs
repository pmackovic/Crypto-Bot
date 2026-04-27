namespace CryptoBot.Exchange.Abstractions.Models;

public sealed record OrderBookLevel(decimal Price, decimal Quantity);

public sealed record OrderBook(
    string Symbol,
    IReadOnlyList<OrderBookLevel> Bids,
    IReadOnlyList<OrderBookLevel> Asks,
    DateTimeOffset Timestamp);
