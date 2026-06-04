using CryptoBot.Configuration;
using CryptoBot.Endpoints;
using CryptoBot.Exchange.Abstractions;
using CryptoBot.Exchange.Bybit;
using CryptoBot.Persistence;
using CryptoBot.Realtime;
using CryptoBot.Security;
using CryptoBot.Services;
using CryptoBot.Strategies;
using CryptoBot.Strategies.Builtin;
using Microsoft.EntityFrameworkCore;
using Polly;
using Polly.Extensions.Http;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Optional local config for the AES master key (gitignored).
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
// Auto-generate the master key on first run so the user never has to touch JSON.
EncryptionKeyBootstrap.EnsureMasterKey(builder);

builder.Host.UseSerilog((ctx, lc) => lc
    .ReadFrom.Configuration(ctx.Configuration)
    .WriteTo.Console()
    .Enrich.FromLogContext());

// Options
builder.Services.Configure<BybitOptions>(builder.Configuration.GetSection(BybitOptions.SectionName));
builder.Services.Configure<EncryptionOptions>(builder.Configuration.GetSection(EncryptionOptions.SectionName));
builder.Services.Configure<BotOptions>(builder.Configuration.GetSection(BotOptions.SectionName));
builder.Services.Configure<CorsOptions>(builder.Configuration.GetSection(CorsOptions.SectionName));

// Make IOptions<BybitOptions>.Value available as a plain BybitOptions for ad-hoc construction.
builder.Services.AddSingleton(sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptionsMonitor<BybitOptions>>().CurrentValue);

// EF Core
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=cryptobot.db"));

// Security
builder.Services.AddSingleton<ICredentialProtector, AesGcmCredentialProtector>();

// HTTP client w/ Polly
builder.Services.AddHttpClient("bybit")
    .AddPolicyHandler(HttpPolicyExtensions
        .HandleTransientHttpError()
        .WaitAndRetryAsync(3, attempt => TimeSpan.FromMilliseconds(200 * Math.Pow(2, attempt))));

// Exchange
builder.Services.AddSingleton<BybitContextProvider>();
builder.Services.AddSingleton<IExchangeClientFactory, BybitExchangeClientFactory>();
builder.Services.AddSingleton<IMarketDataStream, BybitMarketDataStream>();

// Services
builder.Services.AddScoped<CredentialService>();
builder.Services.AddScoped<BotConfigService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddSingleton<MarketDataBroker>();

// Strategies
builder.Services.AddSingleton<IStrategy, NoOpStrategy>();
builder.Services.AddSingleton<IStrategy, BuyTheDipStrategy>();
builder.Services.AddSingleton<IStrategy, MovingAverageCrossStrategy>();
builder.Services.AddSingleton<IStrategy, DcaStrategy>();
builder.Services.AddSingleton<StrategyRegistry>();

// Hosted services
builder.Services.AddHostedService<MarketDataBrokerHost>();
builder.Services.AddHostedService<MarketHubBridge>();
builder.Services.AddHostedService<StrategyRunner>();

// SignalR + CORS
builder.Services.AddSignalR();
builder.Services.AddCors(opts =>
{
    var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? new[] { "http://localhost:5173" };
    opts.AddPolicy("Frontend", p => p
        .WithOrigins(origins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// DB ensure
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

// Load current trading mode (Practice/Live) from DB into the context provider.
await app.Services.GetRequiredService<BybitContextProvider>().LoadAsync();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLogging();
app.UseCors("Frontend");

app.MapHealth();
app.MapSetup();
app.MapCredentials();
app.MapBotConfig();
app.MapAccount();
app.MapMarket();
app.MapOrders();
app.MapStrategies();
app.MapHub<MarketHub>("/hubs/market");

app.Run();
