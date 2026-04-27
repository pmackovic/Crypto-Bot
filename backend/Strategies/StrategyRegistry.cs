using System.Text.Json;
using CryptoBot.Contracts;
using CryptoBot.Persistence;
using CryptoBot.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace CryptoBot.Strategies;

public sealed class StrategyRegistry
{
    private readonly IEnumerable<IStrategy> _strategies;
    private readonly IServiceProvider _services;

    public StrategyRegistry(IEnumerable<IStrategy> strategies, IServiceProvider services)
    {
        _strategies = strategies;
        _services = services;
    }

    public IReadOnlyList<IStrategy> All => _strategies.ToList();

    public async Task<IReadOnlyList<StrategyView>> ListAsync(CancellationToken ct = default)
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var configs = await db.StrategyConfigs.AsNoTracking().ToDictionaryAsync(s => s.Name, ct);

        var views = new List<StrategyView>();
        foreach (var s in _strategies)
        {
            configs.TryGetValue(s.Name, out var cfg);
            views.Add(new StrategyView(
                s.Name,
                cfg?.Enabled ?? false,
                cfg?.ParametersJson ?? "{}",
                cfg?.LastEvaluatedUtc,
                cfg?.LastSignal));
        }
        return views;
    }

    public async Task<StrategyView> UpdateAsync(string name, UpdateStrategyRequest req, CancellationToken ct = default)
    {
        var strategy = _strategies.FirstOrDefault(s => s.Name == name)
            ?? throw new InvalidOperationException($"Strategy '{name}' is not registered.");

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var row = await db.StrategyConfigs.FirstOrDefaultAsync(s => s.Name == name, ct);
        if (row is null)
        {
            row = new StrategyConfig { Name = name };
            db.StrategyConfigs.Add(row);
        }

        if (req.Enabled.HasValue) row.Enabled = req.Enabled.Value;
        if (req.ParametersJson is not null)
        {
            // Validate JSON
            try { using var _ = JsonDocument.Parse(req.ParametersJson); }
            catch (JsonException ex) { throw new InvalidOperationException("ParametersJson is not valid JSON.", ex); }
            row.ParametersJson = req.ParametersJson;
        }
        row.UpdatedUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return new StrategyView(strategy.Name, row.Enabled, row.ParametersJson, row.LastEvaluatedUtc, row.LastSignal);
    }
}
