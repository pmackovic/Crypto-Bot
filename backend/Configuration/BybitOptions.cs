namespace CryptoBot.Configuration;

public sealed class BybitOptions
{
    public const string SectionName = "Bybit";

    public BybitEnvironmentName Environment { get; set; } = BybitEnvironmentName.Testnet;

    public int RecvWindowMs { get; set; } = 5000;

    public BybitEnvironmentUrls Testnet { get; set; } = new();

    public BybitEnvironmentUrls Mainnet { get; set; } = new();

    public BybitEnvironmentUrls Active => Environment == BybitEnvironmentName.Mainnet ? Mainnet : Testnet;

    public bool IsTestnet => Environment == BybitEnvironmentName.Testnet;
}

public sealed class BybitEnvironmentUrls
{
    public string RestBaseUrl { get; set; } = string.Empty;
    public string WsPublicSpotUrl { get; set; } = string.Empty;
    public string WsPrivateUrl { get; set; } = string.Empty;
}

public enum BybitEnvironmentName
{
    Testnet,
    Mainnet
}
