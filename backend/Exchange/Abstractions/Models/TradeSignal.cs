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
    string? Reason = null,
    string? MarketUnit = null) // "quoteCoin" => Quantity is an amount to spend; "baseCoin" => Quantity is coins.
{
    public static TradeSignal None(string symbol, string? reason = null) =>
        new(SignalAction.None, symbol, Reason: reason);

    /// <summary>Market-buy by spending <paramref name="quoteAmount"/> of the quote currency (e.g. USDT).</summary>
    public static TradeSignal Buy(string symbol, decimal quoteAmount, string? reason = null) =>
        new(SignalAction.Buy, symbol, quoteAmount, Reason: reason, MarketUnit: "quoteCoin");

    /// <summary>Market-sell <paramref name="baseQuantity"/> of the base coin.</summary>
    public static TradeSignal SellBase(string symbol, decimal baseQuantity, string? reason = null) =>
        new(SignalAction.Sell, symbol, baseQuantity, Reason: reason, MarketUnit: "baseCoin");
}
