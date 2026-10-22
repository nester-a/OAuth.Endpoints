namespace OAuth.Endpoints.Security;

public interface IClientPrincipalFactory
{
    Task<ClientPrincipal?> CreatePrincipal(string clientId, string clientSecret, CancellationToken cancellationToken = default);
}