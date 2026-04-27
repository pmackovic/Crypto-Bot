using System.Text.Json;

namespace CryptoBot.Exchange.Bybit;

internal static class BybitJsonOptions
{
    public static readonly JsonSerializerOptions Default = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };
}
