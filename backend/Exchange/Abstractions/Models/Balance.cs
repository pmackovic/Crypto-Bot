namespace CryptoBot.Exchange.Abstractions.Models;

public sealed record Balance(
    string Asset,
    decimal Total,
    decimal Available,
    decimal Locked);
