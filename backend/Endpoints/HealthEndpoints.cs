using CryptoBot.Exchange.Abstractions;
using CryptoBot.Exchange.Bybit;

namespace CryptoBot.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealth(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/health", async (
            BybitContextProvider context,
            IExchangeClientFactory factory,
            CancellationToken ct) =>
        {
            var mode = context.Mode.ToString();
            bool reachable = false;
            try
            {
                var client = factory.CreatePublic();
                var tickers = await client.GetTickersAsync(new[] { "BTCUSDT" }, ct);
                reachable = tickers.Count > 0;
            }
            catch { /* swallow — health just reports */ }

            return Results.Ok(new { status = "ok", mode, reachable });
        });

        return routes;
    }
}
