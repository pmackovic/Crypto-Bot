using System.Collections.Concurrent;
using CryptoBot.Exchange.Abstractions;
using CryptoBot.Exchange.Abstractions.Models;

namespace CryptoBot.Services;

public sealed class MarketDataBroker
{
    private readonly IMarketDataStream _stream;
    private readonly ConcurrentDictionary<string, Ticker> _tickers = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, OrderBook> _books = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, int> _tickerSubs = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, int> _bookSubs = new(StringComparer.OrdinalIgnoreCase);

    public MarketDataBroker(IMarketDataStream stream)
    {
        _stream = stream;
        _stream.TickerReceived += OnTicker;
        _stream.OrderBookReceived += OnBook;
    }

    public event Func<Ticker, Task>? TickerUpdated;
    public event Func<OrderBook, Task>? OrderBookUpdated;

    public Ticker? GetCachedTicker(string symbol) =>
        _tickers.TryGetValue(symbol, out var t) ? t : null;

    public OrderBook? GetCachedOrderBook(string symbol) =>
        _books.TryGetValue(symbol, out var b) ? b : null;

    public IReadOnlyDictionary<string, Ticker> GetCachedTickers() => _tickers;

    public async Task SubscribeTickerAsync(string symbol, CancellationToken ct = default)
    {
        var count = _tickerSubs.AddOrUpdate(symbol, 1, (_, v) => v + 1);
        if (count == 1)
        {
            await _stream.SubscribeTickerAsync(symbol, ct);
        }
    }

    public async Task UnsubscribeTickerAsync(string symbol, CancellationToken ct = default)
    {
        if (!_tickerSubs.TryGetValue(symbol, out var current)) return;
        var next = current - 1;
        if (next <= 0)
        {
            _tickerSubs.TryRemove(symbol, out _);
            await _stream.UnsubscribeTickerAsync(symbol, ct);
        }
        else
        {
            _tickerSubs[symbol] = next;
        }
    }

    public async Task SubscribeOrderBookAsync(string symbol, int depth = 50, CancellationToken ct = default)
    {
        var count = _bookSubs.AddOrUpdate(symbol, 1, (_, v) => v + 1);
        if (count == 1)
        {
            await _stream.SubscribeOrderBookAsync(symbol, depth, ct);
        }
    }

    public async Task UnsubscribeOrderBookAsync(string symbol, CancellationToken ct = default)
    {
        if (!_bookSubs.TryGetValue(symbol, out var current)) return;
        var next = current - 1;
        if (next <= 0)
        {
            _bookSubs.TryRemove(symbol, out _);
            await _stream.UnsubscribeOrderBookAsync(symbol, ct);
        }
        else
        {
            _bookSubs[symbol] = next;
        }
    }

    private async Task OnTicker(Ticker ticker)
    {
        _tickers[ticker.Symbol] = ticker;
        var handler = TickerUpdated;
        if (handler is not null) await handler(ticker);
    }

    private async Task OnBook(OrderBook book)
    {
        _books[book.Symbol] = book;
        var handler = OrderBookUpdated;
        if (handler is not null) await handler(book);
    }
}
