using CryptoBot.Configuration;
using CryptoBot.Contracts;
using CryptoBot.Exchange.Abstractions;
using CryptoBot.Exchange.Bybit;
using CryptoBot.Services;

namespace CryptoBot.Endpoints;

public static class SetupEndpoints
{
    public static IEndpointRouteBuilder MapSetup(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/setup");

        group.MapGet("/status", async (
            CredentialService credentials,
            BybitContextProvider context,
            IExchangeClientFactory factory,
            CancellationToken ct) =>
        {
            var hasPractice = await credentials.HasActiveForEnvAsync(true, ct);
            var hasLive = await credentials.HasActiveForEnvAsync(false, ct);

            // Reachability probe
            bool reachable = false;
            try
            {
                var client = factory.CreatePublic();
                var t = await client.GetTickersAsync(new[] { "BTCUSDT" }, ct);
                reachable = t.Count > 0;
            }
            catch { /* report false */ }

            var needsOnboarding = !hasPractice && !hasLive;
            return Results.Ok(new SetupStatusDto(
                needsOnboarding,
                context.Mode.ToString(),
                hasPractice,
                hasLive,
                reachable));
        });

        group.MapPost("/mode", async (
            SetTradingModeRequest req,
            CredentialService credentials,
            BotConfigService bot,
            BybitContextProvider context,
            CancellationToken ct) =>
        {
            if (!Enum.TryParse<TradingMode>(req.Mode, ignoreCase: true, out var mode))
            {
                return Results.BadRequest(new { error = "Mode must be 'Practice' or 'Live'." });
            }

            if (mode == TradingMode.Live)
            {
                if (!req.Confirmed)
                {
                    return Results.BadRequest(new { error = "Switching to Live Trading requires explicit confirmation." });
                }
                var hasLive = await credentials.HasActiveForEnvAsync(isTestnet: false, ct);
                if (!hasLive)
                {
                    return Results.BadRequest(new { error = "No Live Trading credentials saved. Add them first." });
                }
            }

            await bot.SetModeAsync(mode.ToString(), ct);
            await context.SetModeAsync(mode, ct);
            return Results.Ok(new { mode = mode.ToString() });
        });

        return routes;
    }
}
