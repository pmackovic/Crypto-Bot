using CryptoBot.Configuration;
using CryptoBot.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CryptoBot.Exchange.Bybit;

public sealed class BybitContextProvider
{
    private readonly IServiceProvider _services;
    private readonly IOptionsMonitor<BybitOptions> _options;
    private TradingMode _mode = TradingMode.Practice;

    public BybitContextProvider(IServiceProvider services, IOptionsMonitor<BybitOptions> options)
    {
        _services = services;
        _options = options;
    }

    public TradingMode Mode => _mode;

    public bool IsLive => _mode == TradingMode.Live;

    public BybitEnvironmentUrls Current => UrlsFor(_mode);

    public int RecvWindowMs => _options.CurrentValue.RecvWindowMs;

    public BybitEnvironmentUrls UrlsFor(TradingMode mode) =>
        mode == TradingMode.Live ? _options.CurrentValue.Mainnet : _options.CurrentValue.Testnet;

    public event Func<TradingMode, Task>? ModeChanged;

    public async Task LoadAsync(CancellationToken ct = default)
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var cfg = await db.BotConfigs.FirstOrDefaultAsync(ct);
        _mode = ParseMode(cfg?.Mode);
    }

    public async Task SetModeAsync(TradingMode mode, CancellationToken ct = default)
    {
        if (_mode == mode) return;
        _mode = mode;
        var handler = ModeChanged;
        if (handler is not null) await handler(mode);
    }

    public static TradingMode ParseMode(string? raw) =>
        string.Equals(raw, "Live", StringComparison.OrdinalIgnoreCase) ? TradingMode.Live : TradingMode.Practice;
}
