using System.Security.Cryptography;
using System.Text;

namespace CryptoBot.Exchange.Bybit;

public static class BybitSignatureBuilder
{
    public static string Sign(string apiSecret, string timestamp, string apiKey, string recvWindow, string payload)
    {
        var preimage = timestamp + apiKey + recvWindow + payload;
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(apiSecret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(preimage));
        var sb = new StringBuilder(hash.Length * 2);
        foreach (var b in hash) sb.Append(b.ToString("x2"));
        return sb.ToString();
    }
}
