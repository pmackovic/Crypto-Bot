using CryptoBot.Exchange.Abstractions.Models;

namespace CryptoBot.Strategies.Builtin;

/// <summary>
/// Trend-following: buys when the fast simple moving average crosses above the slow one and
/// sells when it crosses back below. The cross is detected from the candle series itself
/// (current vs. previous candle), so it works immediately once enough history is available.
/// Tracks an intended position per symbol in memory (reset on restart).
/// </summary>
public sealed class MovingAverageCrossStrategy : IStrategy
{
    private static readonly StrategyParameterInfo Short =
        new("shortPeriod", "Fast average length",
            "Number of 1-minute candles for the fast moving average.", 9m, 2m, 100m, 1m, "candles");

    private static readonly StrategyParameterInfo Long =
        new("longPeriod", "Slow average length",
            "Number of 1-minute candles for the slow moving average. Should be larger than the fast one.",
            21m, 3m, 200m, 1m, "candles");

    private static readonly StrategyParameterInfo Amount =
        new("orderAmount", "Amount per buy",
            "How much of the quote currency (e.g. USDT) to spend on each buy.", 25m, 1m, 1_000_000m, 1m, "quote");

    private sealed class Position
    {
        public bool Holding;
        public decimal BaseQty;
    }

    private readonly Dictionary<string, Position> _positions = new(StringComparer.OrdinalIgnoreCase);

    public string Name => "MovingAverageCross";
    public string Title => "Moving-average crossover";

    public string Description =>
        "Buys when the fast moving average crosses above the slow one (an uptrend starting) and sells " +
        "when it crosses back below (the uptrend ending).";

    public IReadOnlyList<StrategyParameterInfo> Parameters => new[] { Short, Long, Amount };

    public Task InitializeAsync(StrategyContext context, CancellationToken ct = default) => Task.CompletedTask;

    public Task<TradeSignal> EvaluateAsync(MarketSnapshot snapshot, StrategyParameters p, CancellationToken ct = default)
    {
        var shortN = p.GetInt(Short);
        var longN = p.GetInt(Long);
        if (shortN >= longN) shortN = Math.Max(2, longN - 1);

        var closes = snapshot.RecentKlines.Select(k => k.Close).ToList();
        if (closes.Count < longN + 1)
            return Task.FromResult(TradeSignal.None(snapshot.Symbol, "Waiting for enough price history."));

        var shortNow = Sma(closes, shortN, 0);
        var longNow = Sma(closes, longN, 0);
        var shortPrev = Sma(closes, shortN, 1);
        var longPrev = Sma(closes, longN, 1);

        var pos = GetPosition(snapshot.Symbol);
        var price = snapshot.Ticker.LastPrice;
        var bullishCross = shortPrev <= longPrev && shortNow > longNow;
        var bearishCross = shortPrev >= longPrev && shortNow < longNow;

        if (bullishCross && !pos.Holding && price > 0)
        {
            var amount = p.GetDecimal(Amount);
            pos.Holding = true;
            pos.BaseQty = amount / price;
            return Task.FromResult(TradeSignal.Buy(snapshot.Symbol, amount,
                $"Fast MA crossed above slow MA ({shortNow:0.######} > {longNow:0.######})."));
        }

        if (bearishCross && pos.Holding)
        {
            var qty = pos.BaseQty;
            pos.Holding = false;
            pos.BaseQty = 0m;
            return Task.FromResult(TradeSignal.SellBase(snapshot.Symbol, qty,
                $"Fast MA crossed below slow MA ({shortNow:0.######} < {longNow:0.######})."));
        }

        return Task.FromResult(TradeSignal.None(snapshot.Symbol,
            pos.Holding ? "Holding; trend still up." : "Flat; waiting for a bullish cross."));
    }

    /// <summary>Average of the last <paramref name="period"/> closes, ending <paramref name="offsetFromEnd"/> candles before the latest.</summary>
    private static decimal Sma(IReadOnlyList<decimal> closes, int period, int offsetFromEnd)
    {
        var end = closes.Count - offsetFromEnd; // exclusive
        var start = end - period;
        decimal sum = 0m;
        for (var i = start; i < end; i++) sum += closes[i];
        return sum / period;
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
