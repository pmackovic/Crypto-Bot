using CryptoBot.Configuration;
using CryptoBot.Contracts;
using CryptoBot.Exchange.Abstractions;
using CryptoBot.Exchange.Bybit;
using CryptoBot.Persistence;
using CryptoBot.Persistence.Entities;
using CryptoBot.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CryptoBot.Services;

public sealed class CredentialService
{
    private readonly AppDbContext _db;
    private readonly ICredentialProtector _protector;
    private readonly IHttpClientFactory _httpFactory;
    private readonly IOptionsMonitor<BybitOptions> _bybit;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<CredentialService> _logger;

    public CredentialService(
        AppDbContext db,
        ICredentialProtector protector,
        IHttpClientFactory httpFactory,
        IOptionsMonitor<BybitOptions> bybit,
        ILoggerFactory loggerFactory,
        ILogger<CredentialService> logger)
    {
        _db = db;
        _protector = protector;
        _httpFactory = httpFactory;
        _bybit = bybit;
        _loggerFactory = loggerFactory;
        _logger = logger;
    }

    public async Task<CredentialView> SaveAsync(SaveCredentialRequest req, CancellationToken ct = default)
    {
        if (!string.Equals(req.Exchange, "Bybit", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Only Bybit is supported.");
        }

        // Validate against the env that matches the credential's testnet flag, not the global mode.
        var src = _bybit.CurrentValue;
        var probeOptions = new BybitOptions
        {
            Environment = req.IsTestnet ? BybitEnvironmentName.Testnet : BybitEnvironmentName.Mainnet,
            RecvWindowMs = src.RecvWindowMs,
            Testnet = src.Testnet,
            Mainnet = src.Mainnet,
        };
        var http = _httpFactory.CreateClient("bybit");
        var probe = new BybitExchangeClient(
            http,
            probeOptions,
            req.ApiKey,
            req.ApiSecret,
            _loggerFactory.CreateLogger<BybitExchangeClient>());
        await probe.GetSpotBalancesAsync(ct);

        var existing = await _db.ApiCredentials
            .Where(c => c.Exchange == req.Exchange && c.Label == req.Label && c.IsTestnet == req.IsTestnet)
            .FirstOrDefaultAsync(ct);

        if (existing is null)
        {
            existing = new ApiCredential
            {
                Exchange = req.Exchange,
                Label = req.Label,
                IsTestnet = req.IsTestnet,
                IsActive = true,
                CreatedUtc = DateTimeOffset.UtcNow
            };
            _db.ApiCredentials.Add(existing);
        }

        existing.EncryptedApiKey = _protector.Protect(req.ApiKey);
        existing.EncryptedApiSecret = _protector.Protect(req.ApiSecret);
        existing.IsTestnet = req.IsTestnet;
        existing.IsActive = true;
        existing.LastVerifiedUtc = DateTimeOffset.UtcNow;

        // Deactivate other credentials of the same exchange + same env (one active per env).
        var others = await _db.ApiCredentials
            .Where(c => c.Exchange == req.Exchange && c.IsTestnet == req.IsTestnet && c.Id != existing.Id)
            .ToListAsync(ct);
        foreach (var o in others) o.IsActive = false;

        await _db.SaveChangesAsync(ct);

        return ToView(existing);
    }

    public async Task<IReadOnlyList<CredentialView>> ListAsync(CancellationToken ct = default)
    {
        var rows = await _db.ApiCredentials.AsNoTracking().OrderByDescending(c => c.Id).ToListAsync(ct);
        return rows.Select(ToView).ToList();
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var row = await _db.ApiCredentials.FindAsync(new object?[] { id }, ct);
        if (row is null) return;
        _db.ApiCredentials.Remove(row);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> HasActiveAsync(CancellationToken ct = default) =>
        await _db.ApiCredentials.AnyAsync(c => c.IsActive, ct);

    public async Task<bool> HasActiveForEnvAsync(bool isTestnet, CancellationToken ct = default) =>
        await _db.ApiCredentials.AnyAsync(c => c.IsActive && c.IsTestnet == isTestnet, ct);

    private static CredentialView ToView(ApiCredential c) =>
        new(c.Id, c.Exchange, c.Label, c.IsTestnet, c.IsActive, c.CreatedUtc, c.LastVerifiedUtc);
}
