using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Services;

/// <summary>
/// Handles the <c>client_credentials</c> grant.
/// </summary>
public class DefaultTokenRequestHandler : ITokenRequestHandler, ITokenRequestHandler<ClientCredentialsRequest>
{
    private readonly IClientAccessor clientAccessor;
    private readonly IAccessTokenFactory tokenFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultTokenRequestHandler"/> class.
    /// </summary>
    /// <param name="clientAccessor">Accessor for the authenticated client.</param>
    /// <param name="tokenFactory">Factory used to create access tokens.</param>
    public DefaultTokenRequestHandler(IClientAccessor clientAccessor, IAccessTokenFactory tokenFactory)
    {
        this.clientAccessor = clientAccessor;
        this.tokenFactory = tokenFactory;
    }

    /// <summary>
    /// Issues an access token for the authenticated client.
    /// </summary>
    /// <param name="request">The client credentials request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The token response, or an OAuth error result.</returns>
    public async Task<OAuthResult> HandleAsync(ClientCredentialsRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        
        if(clientAccessor.Client?.Identity is null)
        {
            return OAuthResultsFactory.CreteError(OAuthErrors.InvalidClient);
        }

        var token = await ResourceAwareTokenIssuance
            .CreateTokenAsync(tokenFactory, clientAccessor.Client.Identity, request.Resources, cancellationToken)
            .ConfigureAwait(false);

        return OAuthResultsFactory.CreateTokenResult(token);
    }

    /// <inheritdoc />
    public Task<OAuthResult> HandleAsync(TokenRequest request, CancellationToken cancellationToken = default)
    {
        return request is ClientCredentialsRequest clientCredentials
            ? HandleAsync(clientCredentials, cancellationToken)
            : Task.FromResult(OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest));
    }
}