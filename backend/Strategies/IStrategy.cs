using CryptoBot.Exchange.Abstractions.Models;

namespace CryptoBot.Strategies;

public interface IStrategy
{
    /// <summary>Stable identifier used as the database key and in API routes.</summary>
    string Name { get; }

    /// <summary>Human-friendly name shown in the UI.</summary>
    string Title { get; }

    /// <summary>Plain-language explanation of what the strategy does.</summary>
    string Description { get; }

    /// <summary>The tunable settings this strategy exposes, used to render its config form.</summary>
    IReadOnlyList<StrategyParameterInfo> Parameters { get; }

    Task InitializeAsync(StrategyContext context, CancellationToken ct = default);

    Task<TradeSignal> EvaluateAsync(MarketSnapshot snapshot, StrategyParameters parameters, CancellationToken ct = default);
}
