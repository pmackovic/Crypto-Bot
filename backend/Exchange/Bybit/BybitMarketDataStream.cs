using System.Globalization;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using CryptoBot.Configuration;
using CryptoBot.Exchange.Abstractions;
using CryptoBot.Exchange.Abstractions.Models;

namespace CryptoBot.Exchange.Bybit;

public sealed class BybitMarketDataStream : IMarketDataStream
{
    private readonly BybitContextProvider _context;
    private readonly ILogger<BybitMarketDataStream> _logger;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private readonly HashSet<string> _subscriptions = new();
    private readonly Dictionary<string, OrderBookState> _orderbooks = new();
    private readonly CancellationTokenSource _cts = new();

    private ClientWebSocket? _ws;
    private Task? _readLoop;
    private Task? _pingLoop;

    public BybitMarketDataStream(BybitContextProvider context, ILogger<BybitMarketDataStream> logger)
    {
        _context = context;
        _logger = logger;
        _context.ModeChanged += async _ =>
        {
            try { await RestartAsync(_cts.Token); }
            catch (Exception ex) { _logger.LogWarning(ex, "WS restart on mode change failed"); }
        };
    }

    public event Func<Ticker, Task>? TickerReceived;
    public event Func<OrderBook, Task>? OrderBookReceived;

    public async Task StartAsync(CancellationToken ct = default)
    {
        if (_ws is { State: WebSocketState.Open }) return;
        await ConnectAsync(ct);
    }

    public async Task SubscribeTickerAsync(string symbol, CancellationToken ct = default)
        => await SubscribeAsync($"tickers.{symbol}", ct);

    public async Task UnsubscribeTickerAsync(string symbol, CancellationToken ct = default)
        => await UnsubscribeAsync($"tickers.{symbol}", ct);

    public async Task SubscribeOrderBookAsync(string symbol, int depth = 50, CancellationToken ct = default)
        => await SubscribeAsync($"orderbook.{depth}.{symbol}", ct);

    public async Task UnsubscribeOrderBookAsync(string symbol, CancellationToken ct = default)
    {
        // Try common depths; we don't track which depth was subscribed.
        foreach (var depth in new[] { 1, 50, 200 })
        {
            await UnsubscribeAsync($"orderbook.{depth}.{symbol}", ct);
        }
    }

    public async Task RestartAsync(CancellationToken ct = default)
    {
        try
        {
            if (_ws is { State: WebSocketState.Open })
            {
                await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "mode-change", ct);
            }
        }
        catch { /* swallow */ }
        try { _ws?.Dispose(); } catch { }
        _ws = null;
        await ConnectAsync(ct);
    }

    private async Task ConnectAsync(CancellationToken ct)
    {
        var url = _context.Current.WsPublicSpotUrl;
        _ws = new ClientWebSocket();
        await _ws.ConnectAsync(new Uri(url), ct);
        _logger.LogInformation("Bybit public spot WS connected: {Url}", url);

        _readLoop = Task.Run(() => ReadLoopAsync(_cts.Token));
        _pingLoop = Task.Run(() => PingLoopAsync(_cts.Token));

        // Resubscribe to anything we previously had.
        if (_subscriptions.Count > 0)
        {
            await SendOpAsync("subscribe", _subscriptions.ToArray(), ct);
        }
    }

    private async Task SubscribeAsync(string topic, CancellationToken ct)
    {
        if (!_subscriptions.Add(topic)) return;
        if (_ws is { State: WebSocketState.Open })
        {
            await SendOpAsync("subscribe", new[] { topic }, ct);
        }
    }

    private async Task UnsubscribeAsync(string topic, CancellationToken ct)
    {
        if (!_subscriptions.Remove(topic)) return;
        if (_ws is { State: WebSocketState.Open })
        {
            await SendOpAsync("unsubscribe", new[] { topic }, ct);
        }
    }

    private async Task SendOpAsync(string op, string[] args, CancellationToken ct)
    {
        var msg = new { op, args };
        var json = JsonSerializer.Serialize(msg);
        var bytes = Encoding.UTF8.GetBytes(json);
        await _sendLock.WaitAsync(ct);
        try
        {
            if (_ws is null) return;
            await _ws.SendAsync(bytes, WebSocketMessageType.Text, true, ct);
        }
        finally { _sendLock.Release(); }
    }

    private async Task PingLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(20), ct);
                if (_ws is { State: WebSocketState.Open })
                {
                    await SendOpAsync("ping", Array.Empty<string>(), ct);
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Bybit WS ping loop ended");
        }
    }

    private async Task ReadLoopAsync(CancellationToken ct)
    {
        var buffer = new byte[64 * 1024];
        var sb = new StringBuilder();
        try
        {
            while (!ct.IsCancellationRequested && _ws is not null)
            {
                sb.Clear();
                WebSocketReceiveResult result;
                do
                {
                    result = await _ws.ReceiveAsync(buffer, ct);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        _logger.LogWarning("Bybit WS closed by server: {Status} {Desc}", result.CloseStatus, result.CloseStatusDescription);
                        await ReconnectAsync(ct);
                        return;
                    }
                    sb.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                } while (!result.EndOfMessage);

                var payload = sb.ToString();
                try { await HandleMessageAsync(payload); }
                catch (Exception ex) { _logger.LogError(ex, "Failed to handle WS message: {Payload}", payload); }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Bybit WS read loop dropped — reconnecting");
            await ReconnectAsync(ct);
        }
    }

    private async Task ReconnectAsync(CancellationToken ct)
    {
        try { _ws?.Dispose(); } catch { }
        _ws = null;
        var attempt = 0;
        while (!ct.IsCancellationRequested && attempt < 10)
        {
            try
            {
                attempt++;
                await Task.Delay(TimeSpan.FromSeconds(Math.Min(30, 2 * attempt)), ct);
                await ConnectAsync(ct);
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Reconnect attempt {Attempt} failed", attempt);
            }
        }
    }

    private async Task HandleMessageAsync(string payload)
    {
        using var doc = JsonDocument.Parse(payload);
        var root = doc.RootElement;
        if (root.TryGetProperty("topic", out var topicEl))
        {
            var topic = topicEl.GetString() ?? "";
            if (topic.StartsWith("tickers.", StringComparison.Ordinal))
            {
                await HandleTickerAsync(topic, root);
            }
            else if (topic.StartsWith("orderbook.", StringComparison.Ordinal))
            {
                await HandleOrderBookAsync(topic, root);
            }
        }
    }

    private async Task HandleTickerAsync(string topic, JsonElement root)
    {
        if (!root.TryGetProperty("data", out var data)) return;
        if (data.ValueKind != JsonValueKind.Object) return;
        var symbol = topic.Substring("tickers.".Length);
        var ts = DateTimeOffset.UtcNow;
        var ticker = new Ticker(
            symbol,
            ParseDecimal(data, "lastPrice"),
            ParseDecimalNullable(data, "bid1Price"),
            ParseDecimalNullable(data, "ask1Price"),
            ParseDecimalNullable(data, "highPrice24h"),
            ParseDecimalNullable(data, "lowPrice24h"),
            ParseDecimalNullable(data, "volume24h"),
            ParseDecimalNullable(data, "turnover24h"),
            ParseDecimalNullable(data, "price24hPcnt"),
            ts);
        var handler = TickerReceived;
        if (handler is not null) await handler(ticker);
    }

    private async Task HandleOrderBookAsync(string topic, JsonElement root)
    {
        if (!root.TryGetProperty("data", out var data)) return;
        var type = root.TryGetProperty("type", out var t) ? t.GetString() : "snapshot";
        var symbol = data.TryGetProperty("s", out var s) ? s.GetString() ?? "" : "";
        if (string.IsNullOrEmpty(symbol)) return;

        if (!_orderbooks.TryGetValue(symbol, out var state))
        {
            state = new OrderBookState();
            _orderbooks[symbol] = state;
        }

        if (string.Equals(type, "snapshot", StringComparison.OrdinalIgnoreCase))
        {
            state.Bids.Clear();
            state.Asks.Clear();
        }

        ApplyLevels(state.Bids, data, "b");
        ApplyLevels(state.Asks, data, "a");

        var book = new OrderBook(
            symbol,
            state.Bids.OrderByDescending(kv => kv.Key).Take(50).Select(kv => new OrderBookLevel(kv.Key, kv.Value)).ToList(),
            state.Asks.OrderBy(kv => kv.Key).Take(50).Select(kv => new OrderBookLevel(kv.Key, kv.Value)).ToList(),
            DateTimeOffset.UtcNow);

        var handler = OrderBookReceived;
        if (handler is not null) await handler(book);
    }

    private static void ApplyLevels(SortedDictionary<decimal, decimal> side, JsonElement data, string field)
    {
        if (!data.TryGetProperty(field, out var arr)) return;
        foreach (var lvl in arr.EnumerateArray())
        {
            if (lvl.GetArrayLength() < 2) continue;
            var price = decimal.Parse(lvl[0].GetString() ?? "0", CultureInfo.InvariantCulture);
            var qty = decimal.Parse(lvl[1].GetString() ?? "0", CultureInfo.InvariantCulture);
            if (qty == 0m) side.Remove(price);
            else side[price] = qty;
        }
    }

    private static decimal ParseDecimal(JsonElement el, string name)
    {
        if (!el.TryGetProperty(name, out var v)) return 0m;
        var s = v.ValueKind == JsonValueKind.String ? v.GetString() : v.ToString();
        return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0m;
    }

    private static decimal? ParseDecimalNullable(JsonElement el, string name)
    {
        if (!el.TryGetProperty(name, out var v)) return null;
        var s = v.ValueKind == JsonValueKind.String ? v.GetString() : v.ToString();
        return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : null;
    }

    public async ValueTask DisposeAsync()
    {
        try { _cts.Cancel(); } catch { }
        if (_ws is { State: WebSocketState.Open })
        {
            try { await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "shutdown", CancellationToken.None); }
            catch { }
        }
        _ws?.Dispose();
        _cts.Dispose();
    }

    private sealed class OrderBookState
    {
        public SortedDictionary<decimal, decimal> Bids { get; } = new();
        public SortedDictionary<decimal, decimal> Asks { get; } = new();
    }
}
