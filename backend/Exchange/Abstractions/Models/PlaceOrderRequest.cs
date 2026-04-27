namespace CryptoBot.Exchange.Abstractions.Models;

public sealed record PlaceOrderRequest(
    string Symbol,
    OrderSide Side,
    OrderType Type,
    decimal Quantity,
    decimal? Price = null,
    TimeInForce TimeInForce = TimeInForce.GoodTillCancelled,
    string? ClientOrderId = null,
    string? MarketUnit = null);
