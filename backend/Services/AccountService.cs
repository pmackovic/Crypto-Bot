using CryptoBot.Exchange.Abstractions;
using CryptoBot.Exchange.Abstractions.Models;

namespace CryptoBot.Services;

public sealed class AccountService
{
    private readonly IExchangeClientFactory _factory;
    private readonly ILogger<AccountService> _logger;

    public AccountService(IExchangeClientFactory factory, ILogger<AccountService> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Balance>> GetBalancesAsync(CancellationToken ct = default)
    {
        var client = await _factory.CreateAuthenticatedAsync(ct);
        return await client.GetSpotBalancesAsync(ct);
    }
}
