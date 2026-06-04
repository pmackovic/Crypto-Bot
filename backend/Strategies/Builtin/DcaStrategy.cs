using CryptoBot.Exchange.Abstractions.Models;

namespace CryptoBot.Strategies.Builtin;

/// <summary>
/// Dollar-cost averaging: buys a fixed amount on a fixed time interval, regardless of price.
/// The first buy for a symbol happens one full interval after the strategy first sees it
/// (so a restart doesn't trigger an immediate buy). Schedule state is in memory (reset on restart).
/// </summary>
public sealed class DcaStrategy : IStrategy
{
    private static readonly StrategyParameterInfo Interval =
        new("intervalMinutes", "Buy every",
            "How often to place a recurring buy.", 60m, 1m, 10_080m, 1m, "min");

    private static readonly StrategyParameterInfo Amount =
        new("orderAmount", "Amount per buy",
            "How much of the quote currency (e.g. USDT) to spend on each scheduled buy.", 25m, 1m, 1_000_000m, 1m, "quote");

    private readonly Dictionary<string, DateTimeOffset> _lastBuy = new(StringComparer.OrdinalIgnoreCase);

    public string Name => "Dca";
    public string Title => "DCA (recurring buy)";

    public string Description =>
        "Dollar-cost averaging: buys a fixed amount on a fixed schedule, regardless of price. " +
        "The first buy happens one interval after the bot starts.";

    public IReadOnlyList<StrategyParameterInfo> Parameters => new[] { Interval, Amount };

    public Task InitializeAsync(StrategyContext context, CancellationToken ct = default) => Task.CompletedTask;

    public Task<TradeSignal> EvaluateAsync(MarketSnapshot snapshot, StrategyParameters p, CancellationToken ct = default)
    {
        var now = snapshot.TakenAt;
        var interval = TimeSpan.FromMinutes((double)p.GetInt(Interval));

        if (!_lastBuy.TryGetValue(snapshot.Symbol, out var last))
        {
            _lastBuy[snapshot.Symbol] = now; // seed so the first buy waits a full interval
            return Task.FromResult(TradeSignal.None(snapshot.Symbol,
                $"Scheduled; first buy in about {interval.TotalMinutes:0} min."));
        }

        if (now - last >= interval)
        {
            _lastBuy[snapshot.Symbol] = now;
            var amount = p.GetDecimal(Amount);
            return Task.FromResult(TradeSignal.Buy(snapshot.Symbol, amount,
                $"Scheduled DCA buy ({amount} every {interval.TotalMinutes:0} min)."));
        }

        var due = last + interval;
        return Task.FromResult(TradeSignal.None(snapshot.Symbol, $"Next scheduled buy around {due:HH:mm} UTC."));
    }
}
