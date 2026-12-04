using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Sample;

public sealed class InMemoryClientPrincipalFactory : IClientPrincipalFactory
{
    private const string ClientId = "client";
    private const string ClientSecret = "secret";
    private const string CallbackUri = "http://127.0.0.1:5199/callback";

    public Task<ClientPrincipal?> CreatePrincipal(
        string clientId,
        string clientSecret,
        string? issuer = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (clientId != ClientId || clientSecret != ClientSecret)
        {
            return Task.FromResult<ClientPrincipal?>(null);
        }

        return Task.FromResult<ClientPrincipal?>(CreatePrincipal(clientId));
    }

    public Task<ClientPrincipal?> FindByIdAsync(
        string clientId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(clientId == ClientId ? CreatePrincipal(clientId) : null);
    }

    private static ClientPrincipal CreatePrincipal(string clientId)
    {
        var identity = new ClientIdentity(clientId);
        var principal = new ClientPrincipal(
            identity,
            new HashSet<string>(StringComparer.Ordinal)
            {
                "client_credentials",
                "password",
                "refresh_token",
                "authorization_code",
            },
            new HashSet<Uri> { new(CallbackUri) });

        return principal;
    }
}
