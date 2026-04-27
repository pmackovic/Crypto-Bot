using CryptoBot.Contracts;
using CryptoBot.Strategies;

namespace CryptoBot.Endpoints;

public static class StrategyEndpoints
{
    public static IEndpointRouteBuilder MapStrategies(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/strategies");

        group.MapGet("", async (StrategyRegistry registry, CancellationToken ct) =>
            Results.Ok(await registry.ListAsync(ct)));

        group.MapPut("/{name}", async (string name, UpdateStrategyRequest req, StrategyRegistry registry, CancellationToken ct) =>
        {
            try
            {
                var view = await registry.UpdateAsync(name, req, ct);
                return Results.Ok(view);
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        return routes;
    }
}
