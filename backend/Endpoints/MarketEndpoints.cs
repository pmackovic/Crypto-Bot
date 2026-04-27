using CryptoBot.Exchange.Abstractions;

namespace CryptoBot.Endpoints;

public static class MarketEndpoints
{
    public static IEndpointRouteBuilder MapMarket(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/market/instruments", async (IExchangeClientFactory factory, CancellationToken ct) =>
        {
            var client = factory.CreatePublic();
            var instruments = await client.GetSpotInstrumentsAsync(ct);
            return Results.Ok(instruments);
        });

        routes.MapGet("/api/market/tickers", async (string? symbols, IExchangeClientFactory factory, CancellationToken ct) =>
        {
            var client = factory.CreatePublic();
            var list = string.IsNullOrEmpty(symbols)
                ? Array.Empty<string>()
                : symbols.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var tickers = await client.GetTickersAsync(list, ct);
            return Results.Ok(tickers);
        });

        routes.MapGet("/api/market/klines", async (string symbol, string interval, int? limit, IExchangeClientFactory factory, CancellationToken ct) =>
        {
            var client = factory.CreatePublic();
            var klines = await client.GetKlinesAsync(symbol, interval, limit ?? 200, ct);
            return Results.Ok(klines);
        });

        return routes;
    }
}
