using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Sample;

public sealed class InMemoryClientPrincipalFactory : IClientPrincipalFactory
{
    private const string ClientId = "client";
    private const string ClientSecret = "secret";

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

        var identity = new ClientIdentity(clientId);
        var principal = new ClientPrincipal(
            identity,
            new HashSet<string>(StringComparer.Ordinal) { "client_credentials", "password", "refresh_token" },
            null);

        return Task.FromResult<ClientPrincipal?>(principal);
    }
}
