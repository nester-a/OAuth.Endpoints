using System.Security.Claims;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Services;

/// <summary>
/// Handles the <c>authorization_code</c> grant.
/// </summary>
public class AuthorizationCodeTokenRequestHandler : ITokenRequestHandler<AuthorizationCodeRequest>
{
    private readonly IAuthorizationCodeService authorizationCodes;
    private readonly IClientAccessor clientAccessor;
    private readonly IAccessTokenFactory tokenFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuthorizationCodeTokenRequestHandler"/> class.
    /// </summary>
    /// <param name="authorizationCodes">Service used to redeem authorization codes.</param>
    /// <param name="clientAccessor">Accessor for the authenticated client.</param>
    /// <param name="tokenFactory">Factory used to create access tokens.</param>
    public AuthorizationCodeTokenRequestHandler(
        IAuthorizationCodeService authorizationCodes,
        IClientAccessor clientAccessor,
        IAccessTokenFactory tokenFactory)
    {
        this.authorizationCodes = authorizationCodes;
        this.clientAccessor = clientAccessor;
        this.tokenFactory = tokenFactory;
    }

    /// <summary>
    /// Redeems the authorization code and issues an access token.
    /// </summary>
    /// <param name="request">The authorization code request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The token response, or <c>invalid_grant</c> when the code is invalid.</returns>
    public async Task<OAuthResult> HandleAsync(
        AuthorizationCodeRequest request,
        CancellationToken cancellationToken = default)
    {
        var clientId = clientAccessor.Client?.Identity?.ClientId;
        if (clientId is null)
        {
            return OAuthResultsFactory.CreteError(OAuthErrors.InvalidClient);
        }

        var principal = await authorizationCodes
            .RedeemAsync(request.Code, clientId, request.RedirectUri, cancellationToken)
            .ConfigureAwait(false);

        if (principal?.Identity is not ClaimsIdentity identity)
        {
            return OAuthResultsFactory.CreteError(OAuthErrors.InvalidGrant);
        }

        var token = await tokenFactory
            .CreateTokenAsync(identity, cancellationToken)
            .ConfigureAwait(false);

        return OAuthResultsFactory.CreateTokenResult(token);
    }

    /// <inheritdoc />
    public Task<OAuthResult> HandleAsync(
        TokenRequest request,
        CancellationToken cancellationToken = default)
    {
        return request is AuthorizationCodeRequest authorizationCode
            ? HandleAsync(authorizationCode, cancellationToken)
            : Task.FromResult(OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest));
    }
}
