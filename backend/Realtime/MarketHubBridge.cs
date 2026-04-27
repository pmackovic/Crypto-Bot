using CryptoBot.Exchange.Abstractions.Models;
using CryptoBot.Services;
using Microsoft.AspNetCore.SignalR;

namespace CryptoBot.Realtime;

public sealed class MarketHubBridge : IHostedService
{
    private readonly MarketDataBroker _broker;
    private readonly IHubContext<MarketHub> _hub;

    public MarketHubBridge(MarketDataBroker broker, IHubContext<MarketHub> hub)
    {
        _broker = broker;
        _hub = hub;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _broker.TickerUpdated += OnTicker;
        _broker.OrderBookUpdated += OnBook;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _broker.TickerUpdated -= OnTicker;
        _broker.OrderBookUpdated -= OnBook;
        return Task.CompletedTask;
    }

    private Task OnTicker(Ticker t) =>
        _hub.Clients.Group(MarketHub.TickerGroup(t.Symbol)).SendAsync("TickerUpdate", t);

    private Task OnBook(OrderBook b) =>
        _hub.Clients.Group(MarketHub.BookGroup(b.Symbol)).SendAsync("OrderBookUpdate", b);
}
