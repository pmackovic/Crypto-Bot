using CryptoBot.Exchange.Abstractions.Models;

namespace CryptoBot.Strategies.Builtin;

public sealed class NoOpStrategy : IStrategy
{
    public string Name => "NoOpStrategy";

    public string Title => "Do nothing (safe default)";

    public string Description =>
        "A placeholder that never buys or sells. Use it to confirm the bot pipeline is running without placing any orders.";

    public IReadOnlyList<StrategyParameterInfo> Parameters => Array.Empty<StrategyParameterInfo>();

    public Task InitializeAsync(StrategyContext context, CancellationToken ct = default) => Task.CompletedTask;

    public Task<TradeSignal> EvaluateAsync(MarketSnapshot snapshot, StrategyParameters parameters, CancellationToken ct = default) =>
        Task.FromResult(TradeSignal.None(snapshot.Symbol, "NoOp placeholder — never trades."));
}
