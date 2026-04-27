using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CryptoBot.Security;

public static class EncryptionKeyBootstrap
{
    public static void EnsureMasterKey(WebApplicationBuilder builder)
    {
        var existing = builder.Configuration["Encryption:MasterKey"];
        if (!string.IsNullOrWhiteSpace(existing)) return;

        var keyB64 = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var localPath = Path.Combine(builder.Environment.ContentRootPath, "appsettings.Local.json");

        JsonObject root;
        try
        {
            root = File.Exists(localPath)
                ? (JsonObject?)JsonNode.Parse(File.ReadAllText(localPath)) ?? new JsonObject()
                : new JsonObject();
        }
        catch
        {
            root = new JsonObject();
        }

        var enc = root["Encryption"] as JsonObject ?? new JsonObject();
        enc["MasterKey"] = keyB64;
        root["Encryption"] = enc;

        File.WriteAllText(localPath, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        builder.Configuration["Encryption:MasterKey"] = keyB64;
    }
}
