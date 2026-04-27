using CryptoBot.Exchange.Abstractions.Models;

namespace CryptoBot.Contracts;

public sealed record PlaceOrderRequestDto(
    string Symbol,
    string Side,        // "Buy" | "Sell"
    string Type,        // "Market" | "Limit"
    decimal Quantity,
    decimal? Price,
    string? TimeInForce,
    string? ClientOrderId,
    string? MarketUnit = null); // Bybit spot: "baseCoin" (default) or "quoteCoin" — when "quoteCoin", Quantity is the USDT amount.

public sealed record OrderDto(
    string OrderId,
    string? ClientOrderId,
    string Symbol,
    string Side,
    string Type,
    decimal Quantity,
    decimal? Price,
    decimal FilledQuantity,
    decimal? AveragePrice,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static OrderDto From(OrderResult o) => new(
        o.OrderId,
        o.ClientOrderId,
        o.Symbol,
        o.Side.ToString(),
        o.Type.ToString(),
        o.Quantity,
        o.Price,
        o.FilledQuantity,
        o.AveragePrice,
        o.Status.ToString(),
        o.CreatedAt,
        o.UpdatedAt);
}
