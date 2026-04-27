namespace CryptoBot.Exchange.Abstractions.Models;

public enum SignalAction
{
    None,
    Buy,
    Sell,
    Cancel
}

public sealed record TradeSignal(
    SignalAction Action,
    string Symbol,
    decimal? Quantity = null,
    decimal? LimitPrice = null,
    string? Reason = null)
{
    public static TradeSignal None(string symbol, string? reason = null) =>
        new(SignalAction.None, symbol, Reason: reason);
}
