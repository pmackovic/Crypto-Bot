using CryptoBot.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace CryptoBot.Persistence;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<ApiCredential> ApiCredentials => Set<ApiCredential>();

    public DbSet<BotConfig> BotConfigs => Set<BotConfig>();

    public DbSet<StrategyConfig> StrategyConfigs => Set<StrategyConfig>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ApiCredential>(b =>
        {
            b.HasIndex(x => new { x.Exchange, x.Label, x.IsTestnet }).IsUnique();
            b.Property(x => x.Exchange).HasMaxLength(32).IsRequired();
            b.Property(x => x.Label).HasMaxLength(64).IsRequired();
            b.Property(x => x.EncryptedApiKey).IsRequired();
            b.Property(x => x.EncryptedApiSecret).IsRequired();
        });

        modelBuilder.Entity<BotConfig>(b =>
        {
            b.Property(x => x.MaxOrderNotional).HasConversion<double>();
        });

        modelBuilder.Entity<StrategyConfig>(b =>
        {
            b.HasIndex(x => x.Name).IsUnique();
            b.Property(x => x.Name).HasMaxLength(128).IsRequired();
        });
    }
}
