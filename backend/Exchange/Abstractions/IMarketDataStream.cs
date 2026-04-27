using CryptoBot.Exchange.Abstractions.Models;

namespace CryptoBot.Exchange.Abstractions;

public interface IMarketDataStream : IAsyncDisposable
{
    event Func<Ticker, Task>? TickerReceived;

    event Func<OrderBook, Task>? OrderBookReceived;

    Task StartAsync(CancellationToken ct = default);

    Task SubscribeTickerAsync(string symbol, CancellationToken ct = default);

    Task UnsubscribeTickerAsync(string symbol, CancellationToken ct = default);

    Task SubscribeOrderBookAsync(string symbol, int depth = 50, CancellationToken ct = default);

    Task UnsubscribeOrderBookAsync(string symbol, CancellationToken ct = default);
}
