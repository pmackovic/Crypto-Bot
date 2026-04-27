using CryptoBot.Contracts;
using CryptoBot.Exchange.Abstractions;
using CryptoBot.Exchange.Abstractions.Models;

namespace CryptoBot.Services;

public sealed class OrderService
{
    private readonly IExchangeClientFactory _factory;
    private readonly BotConfigService _botConfig;
    private readonly ILogger<OrderService> _logger;

    public OrderService(IExchangeClientFactory factory, BotConfigService botConfig, ILogger<OrderService> logger)
    {
        _factory = factory;
        _botConfig = botConfig;
        _logger = logger;
    }

    public async Task<OrderResult> PlaceAsync(PlaceOrderRequestDto dto, CancellationToken ct = default)
    {
        if (dto.Quantity <= 0) throw new InvalidOperationException("Quantity must be positive.");
        if (string.IsNullOrWhiteSpace(dto.Symbol)) throw new InvalidOperationException("Symbol is required.");

        var side = dto.Side.Equals("Sell", StringComparison.OrdinalIgnoreCase) ? OrderSide.Sell : OrderSide.Buy;
        var type = dto.Type.Equals("Market", StringComparison.OrdinalIgnoreCase) ? OrderType.Market : OrderType.Limit;
        var tif = dto.TimeInForce switch
        {
            "IOC" => TimeInForce.ImmediateOrCancel,
            "FOK" => TimeInForce.FillOrKill,
            "PostOnly" => TimeInForce.PostOnly,
            _ => TimeInForce.GoodTillCancelled
        };

        if (type == OrderType.Limit && (!dto.Price.HasValue || dto.Price.Value <= 0))
            throw new InvalidOperationException("Limit orders require a positive Price.");

        // Risk cap: notional <= MaxOrderNotional.
        var cfg = await _botConfig.GetAsync(ct);
        var notional = (dto.Price ?? 0m) * dto.Quantity;
        if (cfg.MaxOrderNotional > 0 && notional > 0 && notional > cfg.MaxOrderNotional)
        {
            throw new InvalidOperationException($"Order notional {notional} exceeds MaxOrderNotional {cfg.MaxOrderNotional}.");
        }

        var req = new PlaceOrderRequest(dto.Symbol, side, type, dto.Quantity, dto.Price, tif, dto.ClientOrderId, dto.MarketUnit);
        var client = await _factory.CreateAuthenticatedAsync(ct);
        return await client.PlaceOrderAsync(req, ct);
    }

    public async Task<OrderResult> CancelAsync(string symbol, string orderId, CancellationToken ct = default)
    {
        var client = await _factory.CreateAuthenticatedAsync(ct);
        return await client.CancelOrderAsync(symbol, orderId, ct);
    }

    public async Task<IReadOnlyList<OrderResult>> GetOpenAsync(string? symbol, CancellationToken ct = default)
    {
        var client = await _factory.CreateAuthenticatedAsync(ct);
        return await client.GetOpenOrdersAsync(symbol, ct);
    }
}
