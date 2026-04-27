using CryptoBot.Contracts;
using CryptoBot.Services;

namespace CryptoBot.Endpoints;

public static class CredentialsEndpoints
{
    public static IEndpointRouteBuilder MapCredentials(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/credentials");

        group.MapGet("", async (CredentialService svc, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(ct)));

        group.MapPost("", async (SaveCredentialRequest req, CredentialService svc, CancellationToken ct) =>
        {
            try
            {
                var view = await svc.SaveAsync(req, ct);
                return Results.Ok(view);
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        group.MapDelete("/{id:int}", async (int id, CredentialService svc, CancellationToken ct) =>
        {
            await svc.DeleteAsync(id, ct);
            return Results.NoContent();
        });

        return routes;
    }
}
