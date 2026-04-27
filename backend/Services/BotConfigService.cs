using System.Text.Json;
using CryptoBot.Configuration;
using CryptoBot.Contracts;
using CryptoBot.Persistence;
using CryptoBot.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CryptoBot.Services;

public sealed class BotConfigService
{
    private readonly AppDbContext _db;
    private readonly IOptionsMonitor<BotOptions> _options;

    public BotConfigService(AppDbContext db, IOptionsMonitor<BotOptions> options)
    {
        _db = db;
        _options = options;
    }

    public async Task<BotConfigDto> GetAsync(CancellationToken ct = default)
    {
        var row = await GetOrCreateAsync(ct);
        return ToDto(row);
    }

    public async Task<BotConfigDto> UpdateAsync(UpdateBotConfigRequest req, CancellationToken ct = default)
    {
        var row = await GetOrCreateAsync(ct);
        if (req.IsRunning.HasValue) row.IsRunning = req.IsRunning.Value;
        if (req.PollIntervalMs.HasValue && req.PollIntervalMs.Value >= 250)
            row.PollIntervalMs = req.PollIntervalMs.Value;
        if (req.WatchedSymbols is not null)
            row.WatchedSymbolsJson = JsonSerializer.Serialize(req.WatchedSymbols);
        if (!string.IsNullOrEmpty(req.DefaultSymbol)) row.DefaultSymbol = req.DefaultSymbol!;
        if (req.MaxOrderNotional.HasValue) row.MaxOrderNotional = req.MaxOrderNotional.Value;
        row.UpdatedUtc = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
        return ToDto(row);
    }

    public async Task<BotConfig> GetEntityAsync(CancellationToken ct = default) => await GetOrCreateAsync(ct);

    private async Task<BotConfig> GetOrCreateAsync(CancellationToken ct)
    {
        var row = await _db.BotConfigs.FirstOrDefaultAsync(ct);
        if (row is null)
        {
            row = new BotConfig
            {
                IsRunning = false,
                PollIntervalMs = _options.CurrentValue.DefaultPollIntervalMs,
                WatchedSymbolsJson = JsonSerializer.Serialize(_options.CurrentValue.DefaultWatchedSymbols),
                DefaultSymbol = _options.CurrentValue.DefaultWatchedSymbols.FirstOrDefault() ?? "BTCUSDT",
                MaxOrderNotional = 100m
            };
            _db.BotConfigs.Add(row);
            await _db.SaveChangesAsync(ct);
        }
        return row;
    }

    public async Task SetModeAsync(string mode, CancellationToken ct = default)
    {
        var row = await GetOrCreateAsync(ct);
        row.Mode = mode;
        row.UpdatedUtc = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    private static BotConfigDto ToDto(BotConfig row)
    {
        var symbols = string.IsNullOrWhiteSpace(row.WatchedSymbolsJson)
            ? Array.Empty<string>()
            : JsonSerializer.Deserialize<string[]>(row.WatchedSymbolsJson) ?? Array.Empty<string>();
        return new BotConfigDto(row.IsRunning, row.Mode, row.PollIntervalMs, symbols, row.DefaultSymbol, row.MaxOrderNotional);
    }
}
