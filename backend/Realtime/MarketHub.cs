using CryptoBot.Services;
using Microsoft.AspNetCore.SignalR;

namespace CryptoBot.Realtime;

public sealed class MarketHub : Hub
{
    private readonly MarketDataBroker _broker;

    public MarketHub(MarketDataBroker broker)
    {
        _broker = broker;
    }

    public async Task SubscribeTicker(string symbol)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, TickerGroup(symbol));
        await _broker.SubscribeTickerAsync(symbol);

        var cached = _broker.GetCachedTicker(symbol);
        if (cached is not null)
        {
            await Clients.Caller.SendAsync("TickerUpdate", cached);
        }
    }

    public async Task UnsubscribeTicker(string symbol)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, TickerGroup(symbol));
        await _broker.UnsubscribeTickerAsync(symbol);
    }

    public async Task SubscribeOrderBook(string symbol, int depth = 50)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, BookGroup(symbol));
        await _broker.SubscribeOrderBookAsync(symbol, depth);

        var cached = _broker.GetCachedOrderBook(symbol);
        if (cached is not null)
        {
            await Clients.Caller.SendAsync("OrderBookUpdate", cached);
        }
    }

    public async Task UnsubscribeOrderBook(string symbol)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, BookGroup(symbol));
        await _broker.UnsubscribeOrderBookAsync(symbol);
    }

    internal static string TickerGroup(string symbol) => $"ticker:{symbol.ToUpperInvariant()}";
    internal static string BookGroup(string symbol) => $"book:{symbol.ToUpperInvariant()}";
}
