using CryptoBot.Contracts;
using CryptoBot.Services;

namespace CryptoBot.Endpoints;

public static class BotConfigEndpoints
{
    public static IEndpointRouteBuilder MapBotConfig(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/bot/config");

        group.MapGet("", async (BotConfigService svc, CancellationToken ct) =>
            Results.Ok(await svc.GetAsync(ct)));

        group.MapPut("", async (UpdateBotConfigRequest req, BotConfigService svc, CancellationToken ct) =>
            Results.Ok(await svc.UpdateAsync(req, ct)));

        return routes;
    }
}
