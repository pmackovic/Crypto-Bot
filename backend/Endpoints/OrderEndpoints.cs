using CryptoBot.Contracts;
using CryptoBot.Services;

namespace CryptoBot.Endpoints;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrders(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/orders");

        group.MapPost("", async (PlaceOrderRequestDto req, OrderService svc, CancellationToken ct) =>
        {
            try
            {
                var result = await svc.PlaceAsync(req, ct);
                return Results.Ok(OrderDto.From(result));
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        group.MapGet("/open", async (string? symbol, OrderService svc, CancellationToken ct) =>
        {
            try
            {
                var orders = await svc.GetOpenAsync(symbol, ct);
                return Results.Ok(orders.Select(OrderDto.From));
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        group.MapDelete("/{symbol}/{id}", async (string symbol, string id, OrderService svc, CancellationToken ct) =>
        {
            try
            {
                var result = await svc.CancelAsync(symbol, id, ct);
                return Results.Ok(OrderDto.From(result));
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        return routes;
    }
}
