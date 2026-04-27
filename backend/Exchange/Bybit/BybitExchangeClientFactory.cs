using CryptoBot.Configuration;
using CryptoBot.Exchange.Abstractions;
using CryptoBot.Persistence;
using CryptoBot.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CryptoBot.Exchange.Bybit;

public sealed class BybitExchangeClientFactory : IExchangeClientFactory
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly IOptionsMonitor<BybitOptions> _options;
    private readonly IServiceProvider _services;
    private readonly ICredentialProtector _protector;
    private readonly BybitContextProvider _context;
    private readonly ILoggerFactory _loggerFactory;

    public BybitExchangeClientFactory(
        IHttpClientFactory httpFactory,
        IOptionsMonitor<BybitOptions> options,
        IServiceProvider services,
        ICredentialProtector protector,
        BybitContextProvider context,
        ILoggerFactory loggerFactory)
    {
        _httpFactory = httpFactory;
        _options = options;
        _services = services;
        _protector = protector;
        _context = context;
        _loggerFactory = loggerFactory;
    }

    public IExchangeClient CreatePublic()
    {
        var http = _httpFactory.CreateClient("bybit");
        return new BybitExchangeClient(http, BuildOptionsForCurrentMode(), null, null, _loggerFactory.CreateLogger<BybitExchangeClient>());
    }

    public async Task<IExchangeClient> CreateAuthenticatedAsync(CancellationToken ct = default)
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var wantTestnet = !_context.IsLive;
        var cred = await db.ApiCredentials
            .Where(c => c.Exchange == "Bybit" && c.IsActive && c.IsTestnet == wantTestnet)
            .OrderByDescending(c => c.Id)
            .FirstOrDefaultAsync(ct);
        if (cred is null)
        {
            var label = _context.IsLive ? "Live Trading" : "Practice Mode";
            throw new InvalidOperationException(
                $"No {label} credentials saved. Add them via the Settings page.");
        }

        var apiKey = _protector.Unprotect(cred.EncryptedApiKey);
        var apiSecret = _protector.Unprotect(cred.EncryptedApiSecret);
        var http = _httpFactory.CreateClient("bybit");
        return new BybitExchangeClient(
            http,
            BuildOptionsForCurrentMode(),
            apiKey,
            apiSecret,
            _loggerFactory.CreateLogger<BybitExchangeClient>());
    }

    private BybitOptions BuildOptionsForCurrentMode()
    {
        var src = _options.CurrentValue;
        return new BybitOptions
        {
            Environment = _context.IsLive ? BybitEnvironmentName.Mainnet : BybitEnvironmentName.Testnet,
            RecvWindowMs = src.RecvWindowMs,
            Testnet = src.Testnet,
            Mainnet = src.Mainnet,
        };
    }
}
