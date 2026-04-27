namespace CryptoBot.Contracts;

public sealed record SetupStatusDto(
    bool NeedsOnboarding,
    string Mode,
    bool HasPracticeCredentials,
    bool HasLiveCredentials,
    bool BybitReachable);

public sealed record SetTradingModeRequest(string Mode, bool Confirmed);
