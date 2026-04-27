namespace CryptoBot.Exchange.Abstractions;

public interface IExchangeClientFactory
{
    Task<IExchangeClient> CreateAuthenticatedAsync(CancellationToken ct = default);

    IExchangeClient CreatePublic();
}
