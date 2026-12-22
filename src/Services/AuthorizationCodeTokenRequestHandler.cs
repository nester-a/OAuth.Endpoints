using System.Security.Claims;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Services;

/// <summary>
/// Handles the <c>authorization_code</c> grant.
/// </summary>
/// <remarks>
/// When the registered <see cref="IAuthorizationCodeService"/> implements
/// <see cref="IPkceBoundAuthorizationCodeService"/>, the request <c>code_verifier</c> is passed to
/// the service and a mismatch produces <c>invalid_grant</c>.
/// </remarks>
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

        var redemption = await RedeemAsync(clientId, request, cancellationToken).ConfigureAwait(false);

        if (redemption?.Principal.Identity is not ClaimsIdentity identity)
        {
            return OAuthResultsFactory.CreteError(OAuthErrors.InvalidGrant);
        }

        var resources = ResolveResources(request.Resources, redemption.Resources);
        if (resources is null)
        {
            return OAuthResultsFactory.CreteError(OAuthErrors.InvalidTarget);
        }

        var token = await ResourceAwareTokenIssuance
            .CreateTokenAsync(tokenFactory, identity, resources, cancellationToken)
            .ConfigureAwait(false);

        return OAuthResultsFactory.CreateTokenResult(token);
    }

    private async Task<AuthorizationCodeRedemption?> RedeemAsync(
        string clientId,
        AuthorizationCodeRequest request,
        CancellationToken cancellationToken)
    {
        if (authorizationCodes is IPkceBoundAuthorizationCodeService pkceBound)
        {
            return await pkceBound
                .RedeemWithPkceAsync(
                    request.Code,
                    clientId,
                    request.RedirectUri,
                    request.CodeVerifier,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        if (authorizationCodes is IResourceBoundAuthorizationCodeService resourceBound)
        {
            return await resourceBound
                .RedeemWithResourcesAsync(request.Code, clientId, request.RedirectUri, cancellationToken)
                .ConfigureAwait(false);
        }

        var principal = await authorizationCodes
            .RedeemAsync(request.Code, clientId, request.RedirectUri, cancellationToken)
            .ConfigureAwait(false);

        return principal is null ? null : new AuthorizationCodeRedemption(principal, []);
    }

    private static IReadOnlyList<string>? ResolveResources(
        IReadOnlyList<string> requested,
        IReadOnlyList<string> granted)
    {
        if (requested.Count == 0)
        {
            return granted;
        }

        if (granted.Count == 0)
        {
            return null;
        }

        var grantedSet = new HashSet<string>(granted, StringComparer.Ordinal);
        foreach (var resource in requested)
        {
            if (!grantedSet.Contains(resource))
            {
                return null;
            }
        }

        return requested;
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
