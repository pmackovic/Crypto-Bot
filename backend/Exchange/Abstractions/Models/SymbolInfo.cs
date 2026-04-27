namespace CryptoBot.Exchange.Abstractions.Models;

public sealed record SymbolInfo(
    string Symbol,
    string BaseAsset,
    string QuoteAsset,
    decimal MinOrderQty,
    decimal MaxOrderQty,
    decimal QtyStep,
    decimal MinOrderValue,
    decimal TickSize,
    string Status);
