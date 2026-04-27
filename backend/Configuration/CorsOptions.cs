namespace CryptoBot.Configuration;

public sealed class CorsOptions
{
    public const string SectionName = "Cors";

    public List<string> AllowedOrigins { get; set; } = new() { "http://localhost:5173" };
}
