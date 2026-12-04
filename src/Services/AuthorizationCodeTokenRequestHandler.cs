using System.Security.Claims;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Services;

public class AuthorizationCodeTokenRequestHandler : ITokenRequestHandler<AuthorizationCodeRequest>
{
    private readonly IAuthorizationCodeService authorizationCodes;
    private readonly IClientAccessor clientAccessor;
    private readonly IAccessTokenFactory tokenFactory;

    public AuthorizationCodeTokenRequestHandler(
        IAuthorizationCodeService authorizationCodes,
        IClientAccessor clientAccessor,
        IAccessTokenFactory tokenFactory)
    {
        this.authorizationCodes = authorizationCodes;
        this.clientAccessor = clientAccessor;
        this.tokenFactory = tokenFactory;
    }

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

    public Task<OAuthResult> HandleAsync(
        TokenRequest request,
        CancellationToken cancellationToken = default)
    {
        return request is AuthorizationCodeRequest authorizationCode
            ? HandleAsync(authorizationCode, cancellationToken)
            : Task.FromResult(OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest));
    }
}
