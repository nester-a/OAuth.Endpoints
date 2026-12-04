namespace OAuth.Endpoints.Security;

public interface IClientPrincipalFactory
{
    Task<ClientPrincipal?> CreatePrincipal(string clientId, string clientSecret, string? issuer = null, CancellationToken cancellationToken = default);

    Task<ClientPrincipal?> FindByIdAsync(string clientId, CancellationToken cancellationToken = default);
}
