using System.Globalization;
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

    /// <summary>Serializes a strategy's declared parameter defaults to a JSON object of string values.</summary>
    public static string DefaultParametersJson(IStrategy strategy)
    {
        var defaults = strategy.Parameters.ToDictionary(
            p => p.Key,
            p => p.Default.ToString(CultureInfo.InvariantCulture));
        return JsonSerializer.Serialize(defaults);
    }

    private static string EffectiveParametersJson(IStrategy strategy, StrategyConfig? cfg) =>
        string.IsNullOrWhiteSpace(cfg?.ParametersJson) || cfg!.ParametersJson == "{}"
            ? DefaultParametersJson(strategy)
            : cfg.ParametersJson;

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
                s.Title,
                s.Description,
                cfg?.Enabled ?? false,
                EffectiveParametersJson(s, cfg),
                s.Parameters,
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
            row = new StrategyConfig { Name = name, ParametersJson = DefaultParametersJson(strategy) };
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

        return new StrategyView(
            strategy.Name,
            strategy.Title,
            strategy.Description,
            row.Enabled,
            EffectiveParametersJson(strategy, row),
            strategy.Parameters,
            row.LastEvaluatedUtc,
            row.LastSignal);
    }
}
