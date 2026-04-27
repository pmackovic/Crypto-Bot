namespace CryptoBot.Exchange.Abstractions.Models;

public sealed record OrderResult(
    string OrderId,
    string? ClientOrderId,
    string Symbol,
    OrderSide Side,
    OrderType Type,
    decimal Quantity,
    decimal? Price,
    decimal FilledQuantity,
    decimal? AveragePrice,
    OrderStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
