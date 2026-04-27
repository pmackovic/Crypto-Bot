using CryptoBot.Exchange.Abstractions.Models;

namespace CryptoBot.Exchange.Abstractions;

public interface IExchangeClient
{
    string Name { get; }

    bool IsTestnet { get; }

    Task<IReadOnlyList<Balance>> GetSpotBalancesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<SymbolInfo>> GetSpotInstrumentsAsync(CancellationToken ct = default);

    Task<Ticker> GetTickerAsync(string symbol, CancellationToken ct = default);

    Task<IReadOnlyList<Ticker>> GetTickersAsync(IEnumerable<string> symbols, CancellationToken ct = default);

    Task<IReadOnlyList<Kline>> GetKlinesAsync(string symbol, string interval, int limit, CancellationToken ct = default);

    Task<OrderResult> PlaceOrderAsync(PlaceOrderRequest req, CancellationToken ct = default);

    Task<OrderResult> CancelOrderAsync(string symbol, string orderId, CancellationToken ct = default);

    Task<IReadOnlyList<OrderResult>> GetOpenOrdersAsync(string? symbol, CancellationToken ct = default);
}
