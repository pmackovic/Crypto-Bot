using CryptoBot.Exchange.Abstractions.Models;

namespace CryptoBot.Strategies.Builtin;

/// <summary>
/// Buys when the price dips a set percentage below its recent high, then sells once it has
/// risen a set percentage above the buy price (take-profit). Tracks an intended position
/// per symbol in memory (reset on restart); over-selling is rejected by the exchange.
/// </summary>
public sealed class BuyTheDipStrategy : IStrategy
{
    private static readonly StrategyParameterInfo Drop =
        new("dropPercent", "Buy when price drops by",
            "Buy when the current price falls this far below the recent high.", 3m, 0.1m, 50m, 0.1m, "%");

    private static readonly StrategyParameterInfo TakeProfit =
        new("takeProfitPercent", "Take profit at",
            "Sell once the price rises this much above your buy price.", 5m, 0.1m, 100m, 0.1m, "%");

    private static readonly StrategyParameterInfo Lookback =
        new("lookbackCandles", "Recent-high window",
            "How many 1-minute candles to scan when finding the recent high.", 60m, 5m, 200m, 1m, "candles");

    private static readonly StrategyParameterInfo Amount =
        new("orderAmount", "Amount per buy",
            "How much of the quote currency (e.g. USDT) to spend on each buy.", 25m, 1m, 1_000_000m, 1m, "quote");

    private sealed class Position
    {
        public bool Holding;
        public decimal EntryPrice;
        public decimal BaseQty;
    }

    private readonly Dictionary<string, Position> _positions = new(StringComparer.OrdinalIgnoreCase);

    public string Name => "BuyTheDip";
    public string Title => "Buy the dip / take profit";

    public string Description =>
        "Buys when the price dips a set percentage below its recent high, then sells once it has risen " +
        "a set percentage above your buy price.";

    public IReadOnlyList<StrategyParameterInfo> Parameters => new[] { Drop, TakeProfit, Lookback, Amount };

    public Task InitializeAsync(StrategyContext context, CancellationToken ct = default) => Task.CompletedTask;

    public Task<TradeSignal> EvaluateAsync(MarketSnapshot snapshot, StrategyParameters p, CancellationToken ct = default)
    {
        var price = snapshot.Ticker.LastPrice;
        if (price <= 0) return Task.FromResult(TradeSignal.None(snapshot.Symbol, "No price yet."));

        var pos = GetPosition(snapshot.Symbol);

        if (pos.Holding)
        {
            var target = pos.EntryPrice * (1 + p.GetDecimal(TakeProfit) / 100m);
            if (price >= target)
            {
                var qty = pos.BaseQty;
                pos.Holding = false;
                pos.BaseQty = 0m;
                pos.EntryPrice = 0m;
                return Task.FromResult(TradeSignal.SellBase(snapshot.Symbol, qty,
                    $"Take profit: price {price} reached target {target:0.######}."));
            }
            return Task.FromResult(TradeSignal.None(snapshot.Symbol,
                $"Holding; waiting for take-profit target {target:0.######}."));
        }

        if (snapshot.RecentKlines.Count == 0)
            return Task.FromResult(TradeSignal.None(snapshot.Symbol, "Waiting for price history."));

        var lookback = p.GetInt(Lookback);
        var window = snapshot.RecentKlines.Skip(Math.Max(0, snapshot.RecentKlines.Count - lookback));
        var recentHigh = window.Max(k => k.High);
        var trigger = recentHigh * (1 - p.GetDecimal(Drop) / 100m);

        if (price <= trigger)
        {
            var amount = p.GetDecimal(Amount);
            pos.Holding = true;
            pos.EntryPrice = price;
            pos.BaseQty = amount / price;
            return Task.FromResult(TradeSignal.Buy(snapshot.Symbol, amount,
                $"Dip: price {price} is at/below {trigger:0.######} ({p.GetDecimal(Drop)}% under recent high {recentHigh:0.######})."));
        }

        return Task.FromResult(TradeSignal.None(snapshot.Symbol,
            $"No dip; price {price} above trigger {trigger:0.######}."));
    }

    private Position GetPosition(string symbol)
    {
        if (!_positions.TryGetValue(symbol, out var pos))
        {
            pos = new Position();
            _positions[symbol] = pos;
        }
        return pos;
    }
}
