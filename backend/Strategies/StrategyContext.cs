using CryptoBot.Exchange.Abstractions;

namespace CryptoBot.Strategies;

public sealed class StrategyContext
{
    public StrategyContext(
        IExchangeClient exchange,
        ILogger logger,
        TimeProvider clock,
        IReadOnlyDictionary<string, string> parameters)
    {
        Exchange = exchange;
        Logger = logger;
        Clock = clock;
        Parameters = parameters;
    }

    public IExchangeClient Exchange { get; }

    public ILogger Logger { get; }

    public TimeProvider Clock { get; }

    public IReadOnlyDictionary<string, string> Parameters { get; }
}
