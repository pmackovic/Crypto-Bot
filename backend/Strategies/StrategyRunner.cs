using System.Text.Json;
using CryptoBot.Exchange.Abstractions;
using CryptoBot.Exchange.Abstractions.Models;
using CryptoBot.Persistence;
using CryptoBot.Persistence.Entities;
using CryptoBot.Services;
using Microsoft.EntityFrameworkCore;

namespace CryptoBot.Strategies;

public sealed class StrategyRunner : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly StrategyRegistry _registry;
    private readonly MarketDataBroker _broker;
    private readonly ILogger<StrategyRunner> _logger;

    public StrategyRunner(
        IServiceProvider services,
        StrategyRegistry registry,
        MarketDataBroker broker,
        ILogger<StrategyRunner> logger)
    {
        _services = services;
        _registry = registry;
        _broker = broker;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Initialize each strategy with a public exchange client (no creds required day-1).
        foreach (var s in _registry.All)
        {
            try
            {
                var initContext = await BuildContextAsync(s, "{}", stoppingToken);
                await s.InitializeAsync(initContext, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Strategy {Strategy} failed to initialize", s.Name);
            }
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await TickAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Strategy runner tick failed");
            }

            int delayMs;
            try
            {
                await using var scope = _services.CreateAsyncScope();
                var bot = scope.ServiceProvider.GetRequiredService<BotConfigService>();
                var cfg = await bot.GetAsync(stoppingToken);
                delayMs = Math.Max(250, cfg.PollIntervalMs);
            }
            catch
            {
                delayMs = 5000;
            }

            try { await Task.Delay(delayMs, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var bot = scope.ServiceProvider.GetRequiredService<BotConfigService>();
        var orders = scope.ServiceProvider.GetRequiredService<OrderService>();
        var cfg = await bot.GetAsync(ct);

        var symbols = cfg.WatchedSymbols.Count > 0 ? cfg.WatchedSymbols : new[] { cfg.DefaultSymbol };
        if (symbols.Count == 0) return;

        var configs = await db.StrategyConfigs.ToDictionaryAsync(s => s.Name, ct);
        var enabledStrategies = _registry.All
            .Where(s => configs.TryGetValue(s.Name, out var c) && c.Enabled)
            .ToList();

        // Day-1: NoOpStrategy is registered. If StrategyConfigs row missing for it, auto-create + enable
        // so the user can see end-to-end pipeline working without manual setup.
        foreach (var s in _registry.All)
        {
            if (!configs.ContainsKey(s.Name))
            {
                var row = new StrategyConfig { Name = s.Name, Enabled = s is Builtin.NoOpStrategy };
                db.StrategyConfigs.Add(row);
                configs[s.Name] = row;
                if (row.Enabled) enabledStrategies.Add(s);
            }
        }
        await db.SaveChangesAsync(ct);

        if (enabledStrategies.Count == 0) return;

        foreach (var symbol in symbols)
        {
            var ticker = _broker.GetCachedTicker(symbol);
            if (ticker is null) continue;
            var book = _broker.GetCachedOrderBook(symbol);
            var snapshot = new MarketSnapshot(symbol, ticker, book, Array.Empty<Kline>(), DateTimeOffset.UtcNow);

            foreach (var strategy in enabledStrategies)
            {
                TradeSignal signal;
                try
                {
                    signal = await strategy.EvaluateAsync(snapshot, ct);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Strategy {Strategy} threw on {Symbol}", strategy.Name, symbol);
                    continue;
                }

                _logger.LogInformation(
                    "strategy={Strategy} symbol={Symbol} action={Action} executor={Executor}",
                    strategy.Name, symbol, signal.Action, cfg.IsRunning ? "enabled" : "disabled");

                var row = configs[strategy.Name];
                row.LastEvaluatedUtc = DateTimeOffset.UtcNow;
                row.LastSignal = signal.Action.ToString();

                if (cfg.IsRunning && signal.Action is SignalAction.Buy or SignalAction.Sell)
                {
                    try
                    {
                        var dto = new Contracts.PlaceOrderRequestDto(
                            signal.Symbol,
                            signal.Action == SignalAction.Buy ? "Buy" : "Sell",
                            signal.LimitPrice.HasValue ? "Limit" : "Market",
                            signal.Quantity ?? 0m,
                            signal.LimitPrice,
                            "GTC",
                            $"strat-{strategy.Name}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}");
                        var result = await orders.PlaceAsync(dto, ct);
                        _logger.LogInformation("Strategy {Strategy} placed order {OrderId}", strategy.Name, result.OrderId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Strategy {Strategy} order placement failed", strategy.Name);
                    }
                }
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private async Task<StrategyContext> BuildContextAsync(IStrategy s, string parametersJson, CancellationToken ct)
    {
        var factory = _services.GetRequiredService<IExchangeClientFactory>();
        IExchangeClient client;
        try { client = await factory.CreateAuthenticatedAsync(ct); }
        catch { client = factory.CreatePublic(); }

        Dictionary<string, string> parameters;
        try
        {
            parameters = JsonSerializer.Deserialize<Dictionary<string, string>>(parametersJson) ?? new();
        }
        catch
        {
            parameters = new();
        }

        return new StrategyContext(
            client,
            _services.GetRequiredService<ILoggerFactory>().CreateLogger(s.GetType()),
            TimeProvider.System,
            parameters);
    }
}
