using CryptoBot.Exchange.Abstractions.Models;

namespace CryptoBot.Strategies;

public interface IStrategy
{
    string Name { get; }

    Task InitializeAsync(StrategyContext context, CancellationToken ct = default);

    Task<TradeSignal> EvaluateAsync(MarketSnapshot snapshot, CancellationToken ct = default);
}
