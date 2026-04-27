using CryptoBot.Configuration;
using CryptoBot.Exchange.Abstractions;
using Microsoft.Extensions.Options;

namespace CryptoBot.Services;

public sealed class MarketDataBrokerHost : IHostedService
{
    private readonly IMarketDataStream _stream;
    private readonly MarketDataBroker _broker;
    private readonly IOptionsMonitor<BotOptions> _bot;
    private readonly ILogger<MarketDataBrokerHost> _logger;

    public MarketDataBrokerHost(
        IMarketDataStream stream,
        MarketDataBroker broker,
        IOptionsMonitor<BotOptions> bot,
        ILogger<MarketDataBrokerHost> logger)
    {
        _stream = stream;
        _broker = broker;
        _bot = bot;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _stream.StartAsync(cancellationToken);
            foreach (var symbol in _bot.CurrentValue.DefaultWatchedSymbols)
            {
                await _broker.SubscribeTickerAsync(symbol, cancellationToken);
            }
            _logger.LogInformation("Market data broker started; watching {Count} default symbol(s).", _bot.CurrentValue.DefaultWatchedSymbols.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start market data broker.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
