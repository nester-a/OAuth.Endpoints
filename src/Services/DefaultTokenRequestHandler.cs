using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Services;

public class DefaultTokenRequestHandler : ITokenRequestHandler, ITokenRequestHandler<ClientCredentialsRequest>
{
    private readonly IClientAccessor clientAccessor;
    private readonly IAccessTokenFactory tokenFactory;

    public DefaultTokenRequestHandler(IClientAccessor clientAccessor, IAccessTokenFactory tokenFactory)
    {
        this.clientAccessor = clientAccessor;
        this.tokenFactory = tokenFactory;
    }

    public async Task<OAuthResult> HandleAsync(ClientCredentialsRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        
        if(clientAccessor.Client?.Identity is null)
        {
            return OAuthResultsFactory.CreteError(OAuthErrors.InvalidClient);
        }

        var token = await tokenFactory.CreateTokenAsync(clientAccessor.Client.Identity, cancellationToken);

        return OAuthResultsFactory.CreateTokenResult(token);
    }

    public Task<OAuthResult> HandleAsync(TokenRequest request, CancellationToken cancellationToken = default)
    {
        return request is ClientCredentialsRequest clientCredentials
            ? HandleAsync(clientCredentials, cancellationToken)
            : Task.FromResult(OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest));
    }
}