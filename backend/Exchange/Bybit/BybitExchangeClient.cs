using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CryptoBot.Configuration;
using CryptoBot.Exchange.Abstractions;
using CryptoBot.Exchange.Abstractions.Models;

namespace CryptoBot.Exchange.Bybit;

public sealed class BybitExchangeClient : IExchangeClient
{
    private const string Category = "spot";
    private const string AccountType = "UNIFIED";

    private readonly HttpClient _http;
    private readonly BybitOptions _options;
    private readonly string? _apiKey;
    private readonly string? _apiSecret;
    private readonly ILogger<BybitExchangeClient> _logger;

    public BybitExchangeClient(
        HttpClient http,
        BybitOptions options,
        string? apiKey,
        string? apiSecret,
        ILogger<BybitExchangeClient> logger)
    {
        _http = http;
        _options = options;
        _apiKey = apiKey;
        _apiSecret = apiSecret;
        _logger = logger;
        _http.BaseAddress = new Uri(options.Active.RestBaseUrl);
    }

    public string Name => "Bybit";

    public bool IsTestnet => _options.IsTestnet;

    public async Task<IReadOnlyList<Balance>> GetSpotBalancesAsync(CancellationToken ct = default)
    {
        EnsureCredentials();
        using var resp = await SendSignedAsync(HttpMethod.Get, "/v5/account/wallet-balance", $"accountType={AccountType}", null, ct);
        await EnsureOkAsync(resp, ct);
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        ThrowIfNotZeroRetCode(doc);
        var list = new List<Balance>();
        if (doc.RootElement.TryGetProperty("result", out var result)
            && result.TryGetProperty("list", out var accounts))
        {
            foreach (var account in accounts.EnumerateArray())
            {
                if (!account.TryGetProperty("coin", out var coins)) continue;
                foreach (var coin in coins.EnumerateArray())
                {
                    var asset = coin.GetProperty("coin").GetString() ?? string.Empty;
                    var total = ParseDecimalOrZero(coin, "walletBalance");
                    var available = ParseDecimalOrZero(coin, "availableToWithdraw");
                    var locked = ParseDecimalOrZero(coin, "locked");
                    if (total <= 0 && available <= 0 && locked <= 0) continue;
                    list.Add(new Balance(asset, total, available, locked));
                }
            }
        }
        return list;
    }

    public async Task<IReadOnlyList<SymbolInfo>> GetSpotInstrumentsAsync(CancellationToken ct = default)
    {
        using var resp = await _http.GetAsync($"/v5/market/instruments-info?category={Category}", ct);
        await EnsureOkAsync(resp, ct);
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        ThrowIfNotZeroRetCode(doc);
        var list = new List<SymbolInfo>();
        if (doc.RootElement.TryGetProperty("result", out var result)
            && result.TryGetProperty("list", out var arr))
        {
            foreach (var el in arr.EnumerateArray())
            {
                var symbol = el.GetProperty("symbol").GetString() ?? string.Empty;
                var baseAsset = el.GetProperty("baseCoin").GetString() ?? string.Empty;
                var quote = el.GetProperty("quoteCoin").GetString() ?? string.Empty;
                var status = el.GetProperty("status").GetString() ?? "Unknown";

                decimal minQty = 0, maxQty = 0, qtyStep = 0, minNotional = 0, tickSize = 0;
                if (el.TryGetProperty("lotSizeFilter", out var lot))
                {
                    minQty = ParseDecimalOrZero(lot, "minOrderQty");
                    maxQty = ParseDecimalOrZero(lot, "maxOrderQty");
                    qtyStep = ParseDecimalOrZero(lot, "basePrecision");
                    minNotional = ParseDecimalOrZero(lot, "minOrderAmt");
                }
                if (el.TryGetProperty("priceFilter", out var pf))
                {
                    tickSize = ParseDecimalOrZero(pf, "tickSize");
                }

                list.Add(new SymbolInfo(symbol, baseAsset, quote, minQty, maxQty, qtyStep, minNotional, tickSize, status));
            }
        }
        return list;
    }

    public async Task<Ticker> GetTickerAsync(string symbol, CancellationToken ct = default)
    {
        var tickers = await GetTickersAsync(new[] { symbol }, ct);
        return tickers.FirstOrDefault()
            ?? throw new InvalidOperationException($"No ticker returned for {symbol}.");
    }

    public async Task<IReadOnlyList<Ticker>> GetTickersAsync(IEnumerable<string> symbols, CancellationToken ct = default)
    {
        var symbolList = symbols.ToList();
        var url = $"/v5/market/tickers?category={Category}";
        if (symbolList.Count == 1)
        {
            url += $"&symbol={Uri.EscapeDataString(symbolList[0])}";
        }
        using var resp = await _http.GetAsync(url, ct);
        await EnsureOkAsync(resp, ct);
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        ThrowIfNotZeroRetCode(doc);
        var ts = DateTimeOffset.UtcNow;
        var list = new List<Ticker>();
        if (doc.RootElement.TryGetProperty("result", out var result)
            && result.TryGetProperty("list", out var arr))
        {
            var requested = new HashSet<string>(symbolList, StringComparer.OrdinalIgnoreCase);
            foreach (var el in arr.EnumerateArray())
            {
                var symbol = el.GetProperty("symbol").GetString() ?? string.Empty;
                if (symbolList.Count > 1 && !requested.Contains(symbol)) continue;
                list.Add(new Ticker(
                    symbol,
                    ParseDecimalOrZero(el, "lastPrice"),
                    ParseDecimalNullable(el, "bid1Price"),
                    ParseDecimalNullable(el, "ask1Price"),
                    ParseDecimalNullable(el, "highPrice24h"),
                    ParseDecimalNullable(el, "lowPrice24h"),
                    ParseDecimalNullable(el, "volume24h"),
                    ParseDecimalNullable(el, "turnover24h"),
                    ParseDecimalNullable(el, "price24hPcnt"),
                    ts));
            }
        }
        return list;
    }

    public async Task<IReadOnlyList<Kline>> GetKlinesAsync(string symbol, string interval, int limit, CancellationToken ct = default)
    {
        var url = $"/v5/market/kline?category={Category}&symbol={Uri.EscapeDataString(symbol)}&interval={Uri.EscapeDataString(interval)}&limit={limit}";
        using var resp = await _http.GetAsync(url, ct);
        await EnsureOkAsync(resp, ct);
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        ThrowIfNotZeroRetCode(doc);
        var list = new List<Kline>();
        if (doc.RootElement.TryGetProperty("result", out var result)
            && result.TryGetProperty("list", out var arr))
        {
            foreach (var row in arr.EnumerateArray())
            {
                // Bybit returns: [start, open, high, low, close, volume, turnover]
                var startMs = long.Parse(row[0].GetString() ?? "0", CultureInfo.InvariantCulture);
                list.Add(new Kline(
                    symbol,
                    DateTimeOffset.FromUnixTimeMilliseconds(startMs),
                    decimal.Parse(row[1].GetString() ?? "0", CultureInfo.InvariantCulture),
                    decimal.Parse(row[2].GetString() ?? "0", CultureInfo.InvariantCulture),
                    decimal.Parse(row[3].GetString() ?? "0", CultureInfo.InvariantCulture),
                    decimal.Parse(row[4].GetString() ?? "0", CultureInfo.InvariantCulture),
                    decimal.Parse(row[5].GetString() ?? "0", CultureInfo.InvariantCulture),
                    decimal.Parse(row[6].GetString() ?? "0", CultureInfo.InvariantCulture)));
            }
        }
        list.Reverse(); // Bybit returns newest first; we want chronological
        return list;
    }

    public async Task<OrderResult> PlaceOrderAsync(PlaceOrderRequest req, CancellationToken ct = default)
    {
        EnsureCredentials();
        var body = new Dictionary<string, object?>
        {
            ["category"] = Category,
            ["symbol"] = req.Symbol,
            ["side"] = req.Side == OrderSide.Buy ? "Buy" : "Sell",
            ["orderType"] = req.Type == OrderType.Market ? "Market" : "Limit",
            ["qty"] = req.Quantity.ToString(CultureInfo.InvariantCulture),
            ["timeInForce"] = MapTif(req.TimeInForce),
        };
        if (req.Type == OrderType.Limit && req.Price.HasValue)
        {
            body["price"] = req.Price.Value.ToString(CultureInfo.InvariantCulture);
        }
        if (!string.IsNullOrEmpty(req.ClientOrderId))
        {
            body["orderLinkId"] = req.ClientOrderId;
        }
        if (!string.IsNullOrEmpty(req.MarketUnit))
        {
            body["marketUnit"] = req.MarketUnit;
        }

        var json = JsonSerializer.Serialize(body, BybitJsonOptions.Default);
        using var resp = await SendSignedAsync(HttpMethod.Post, "/v5/order/create", null, json, ct);
        await EnsureOkAsync(resp, ct);
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        ThrowIfNotZeroRetCode(doc);

        var result = doc.RootElement.GetProperty("result");
        var orderId = result.GetProperty("orderId").GetString() ?? string.Empty;
        var clientOrderId = result.TryGetProperty("orderLinkId", out var linkId) ? linkId.GetString() : null;
        var now = DateTimeOffset.UtcNow;

        return new OrderResult(
            orderId,
            clientOrderId,
            req.Symbol,
            req.Side,
            req.Type,
            req.Quantity,
            req.Price,
            FilledQuantity: 0m,
            AveragePrice: null,
            OrderStatus.New,
            now,
            now);
    }

    public async Task<OrderResult> CancelOrderAsync(string symbol, string orderId, CancellationToken ct = default)
    {
        EnsureCredentials();
        var body = new Dictionary<string, object?>
        {
            ["category"] = Category,
            ["symbol"] = symbol,
            ["orderId"] = orderId
        };
        var json = JsonSerializer.Serialize(body, BybitJsonOptions.Default);
        using var resp = await SendSignedAsync(HttpMethod.Post, "/v5/order/cancel", null, json, ct);
        await EnsureOkAsync(resp, ct);
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        ThrowIfNotZeroRetCode(doc);

        var now = DateTimeOffset.UtcNow;
        return new OrderResult(
            orderId,
            null,
            symbol,
            OrderSide.Buy,
            OrderType.Limit,
            0m,
            null,
            0m,
            null,
            OrderStatus.Cancelled,
            now,
            now);
    }

    public async Task<IReadOnlyList<OrderResult>> GetOpenOrdersAsync(string? symbol, CancellationToken ct = default)
    {
        EnsureCredentials();
        var query = $"category={Category}";
        if (!string.IsNullOrEmpty(symbol)) query += $"&symbol={Uri.EscapeDataString(symbol)}";
        using var resp = await SendSignedAsync(HttpMethod.Get, "/v5/order/realtime", query, null, ct);
        await EnsureOkAsync(resp, ct);
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        ThrowIfNotZeroRetCode(doc);

        var list = new List<OrderResult>();
        if (doc.RootElement.TryGetProperty("result", out var result)
            && result.TryGetProperty("list", out var arr))
        {
            foreach (var el in arr.EnumerateArray())
            {
                list.Add(MapOrder(el));
            }
        }
        return list;
    }

    private async Task<HttpResponseMessage> SendSignedAsync(HttpMethod method, string path, string? query, string? body, CancellationToken ct)
    {
        if (_apiKey is null || _apiSecret is null)
        {
            throw new InvalidOperationException("API credentials not set on this client.");
        }

        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
        var recvWindow = _options.RecvWindowMs.ToString(CultureInfo.InvariantCulture);
        var payload = method == HttpMethod.Get ? (query ?? string.Empty) : (body ?? string.Empty);
        var signature = BybitSignatureBuilder.Sign(_apiSecret, timestamp, _apiKey, recvWindow, payload);

        var url = path;
        if (method == HttpMethod.Get && !string.IsNullOrEmpty(query)) url += "?" + query;

        using var req = new HttpRequestMessage(method, url);
        req.Headers.Add("X-BAPI-API-KEY", _apiKey);
        req.Headers.Add("X-BAPI-TIMESTAMP", timestamp);
        req.Headers.Add("X-BAPI-RECV-WINDOW", recvWindow);
        req.Headers.Add("X-BAPI-SIGN", signature);
        if (method != HttpMethod.Get && body is not null)
        {
            req.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }
        return await _http.SendAsync(req, ct);
    }

    private void EnsureCredentials()
    {
        if (_apiKey is null || _apiSecret is null)
            throw new InvalidOperationException("Authenticated request requires API credentials. Save them via Settings first.");
    }

    private static async Task EnsureOkAsync(HttpResponseMessage resp, CancellationToken ct)
    {
        if (!resp.IsSuccessStatusCode)
        {
            var text = await resp.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"Bybit returned {(int)resp.StatusCode}: {text}");
        }
    }

    private static void ThrowIfNotZeroRetCode(JsonDocument doc)
    {
        var root = doc.RootElement;
        if (root.TryGetProperty("retCode", out var code))
        {
            var ret = code.GetInt32();
            if (ret != 0)
            {
                var msg = root.TryGetProperty("retMsg", out var m) ? m.GetString() : "";
                throw new InvalidOperationException($"Bybit error {ret}: {msg}");
            }
        }
    }

    private static decimal ParseDecimalOrZero(JsonElement el, string prop)
    {
        if (!el.TryGetProperty(prop, out var v)) return 0m;
        return v.ValueKind switch
        {
            JsonValueKind.String => decimal.TryParse(v.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0m,
            JsonValueKind.Number => v.GetDecimal(),
            _ => 0m
        };
    }

    private static decimal? ParseDecimalNullable(JsonElement el, string prop)
    {
        if (!el.TryGetProperty(prop, out var v)) return null;
        return v.ValueKind switch
        {
            JsonValueKind.String => decimal.TryParse(v.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : null,
            JsonValueKind.Number => v.GetDecimal(),
            _ => null
        };
    }

    private static string MapTif(TimeInForce tif) => tif switch
    {
        TimeInForce.GoodTillCancelled => "GTC",
        TimeInForce.ImmediateOrCancel => "IOC",
        TimeInForce.FillOrKill => "FOK",
        TimeInForce.PostOnly => "PostOnly",
        _ => "GTC"
    };

    private static OrderStatus MapStatus(string? raw) => raw switch
    {
        "New" => OrderStatus.New,
        "PartiallyFilled" => OrderStatus.PartiallyFilled,
        "Filled" => OrderStatus.Filled,
        "Cancelled" => OrderStatus.Cancelled,
        "Rejected" => OrderStatus.Rejected,
        "Untriggered" => OrderStatus.Untriggered,
        "Triggered" => OrderStatus.Triggered,
        "Deactivated" => OrderStatus.Deactivated,
        _ => OrderStatus.Unknown
    };

    private static OrderResult MapOrder(JsonElement el)
    {
        var symbol = el.GetProperty("symbol").GetString() ?? string.Empty;
        var sideStr = el.TryGetProperty("side", out var s) ? s.GetString() : "Buy";
        var typeStr = el.TryGetProperty("orderType", out var t) ? t.GetString() : "Limit";
        var orderId = el.GetProperty("orderId").GetString() ?? string.Empty;
        var linkId = el.TryGetProperty("orderLinkId", out var l) ? l.GetString() : null;
        var qty = ParseDecimalOrZero(el, "qty");
        var price = ParseDecimalNullable(el, "price");
        var filled = ParseDecimalOrZero(el, "cumExecQty");
        var avg = ParseDecimalNullable(el, "avgPrice");
        var status = MapStatus(el.TryGetProperty("orderStatus", out var st) ? st.GetString() : null);
        var createdMs = el.TryGetProperty("createdTime", out var ct) && long.TryParse(ct.GetString(), out var c) ? c : 0;
        var updatedMs = el.TryGetProperty("updatedTime", out var ut) && long.TryParse(ut.GetString(), out var u) ? u : 0;
        return new OrderResult(
            orderId,
            linkId,
            symbol,
            sideStr == "Sell" ? OrderSide.Sell : OrderSide.Buy,
            typeStr == "Market" ? OrderType.Market : OrderType.Limit,
            qty,
            price,
            filled,
            avg,
            status,
            createdMs > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(createdMs) : DateTimeOffset.UtcNow,
            updatedMs > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(updatedMs) : DateTimeOffset.UtcNow);
    }
}
