using CryptoBot.Services;

namespace CryptoBot.Endpoints;

public static class AccountEndpoints
{
    public static IEndpointRouteBuilder MapAccount(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/account/balances", async (AccountService svc, CancellationToken ct) =>
        {
            try
            {
                var balances = await svc.GetBalancesAsync(ct);
                return Results.Ok(balances);
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        return routes;
    }
}
