using CryptoBot.Exchange.Abstractions.Models;

namespace CryptoBot.Strategies.Builtin;

public sealed class NoOpStrategy : IStrategy
{
    public string Name => "NoOpStrategy";

    public Task InitializeAsync(StrategyContext context, CancellationToken ct = default) => Task.CompletedTask;

    public Task<TradeSignal> EvaluateAsync(MarketSnapshot snapshot, CancellationToken ct = default) =>
        Task.FromResult(TradeSignal.None(snapshot.Symbol, "NoOp placeholder — drop in real logic later."));
}
