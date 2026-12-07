using System.Security.Claims;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Services;

/// <summary>
/// Handles the <c>refresh_token</c> grant.
/// </summary>
public class RefreshTokenRequestHandler : ITokenRequestHandler<RefreshTokenRequest>
{
    private readonly IRefreshTokenGrantValidator validator;
    private readonly IClientAccessor clientAccessor;
    private readonly IAccessTokenFactory tokenFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="RefreshTokenRequestHandler"/> class.
    /// </summary>
    /// <param name="validator">Validator for refresh tokens.</param>
    /// <param name="clientAccessor">Accessor for the authenticated client.</param>
    /// <param name="tokenFactory">Factory used to create access tokens.</param>
    public RefreshTokenRequestHandler(
        IRefreshTokenGrantValidator validator,
        IClientAccessor clientAccessor,
        IAccessTokenFactory tokenFactory)
    {
        this.validator = validator;
        this.clientAccessor = clientAccessor;
        this.tokenFactory = tokenFactory;
    }

    /// <summary>
    /// Validates the refresh token and issues a new access token.
    /// </summary>
    /// <param name="request">The refresh token request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The token response, or <c>invalid_grant</c> when the token is invalid.</returns>
    public async Task<OAuthResult> HandleAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        var clientId = clientAccessor.Client?.Identity?.ClientId;
        if (clientId is null)
        {
            return OAuthResultsFactory.CreteError(OAuthErrors.InvalidClient);
        }

        var principal = await validator
            .ValidateAsync(request.RefreshToken, clientId, cancellationToken)
            .ConfigureAwait(false);

        if (principal?.Identity is not ClaimsIdentity identity)
        {
            return OAuthResultsFactory.CreteError(OAuthErrors.InvalidGrant);
        }

        var token = await ResourceAwareTokenIssuance
            .CreateTokenAsync(tokenFactory, identity, request.Resources, cancellationToken)
            .ConfigureAwait(false);

        return OAuthResultsFactory.CreateTokenResult(token);
    }

    /// <inheritdoc />
    public Task<OAuthResult> HandleAsync(
        TokenRequest request,
        CancellationToken cancellationToken = default)
    {
        return request is RefreshTokenRequest refreshToken
            ? HandleAsync(refreshToken, cancellationToken)
            : Task.FromResult(OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest));
    }
}
