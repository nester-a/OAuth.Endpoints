using System.Security.Claims;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Services;

public class RefreshTokenRequestHandler : ITokenRequestHandler<RefreshTokenRequest>
{
    private readonly IRefreshTokenGrantValidator validator;
    private readonly IClientAccessor clientAccessor;
    private readonly IAccessTokenFactory tokenFactory;

    public RefreshTokenRequestHandler(
        IRefreshTokenGrantValidator validator,
        IClientAccessor clientAccessor,
        IAccessTokenFactory tokenFactory)
    {
        this.validator = validator;
        this.clientAccessor = clientAccessor;
        this.tokenFactory = tokenFactory;
    }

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

        var token = await tokenFactory
            .CreateTokenAsync(identity, cancellationToken)
            .ConfigureAwait(false);

        return OAuthResultsFactory.CreateTokenResult(token);
    }

    public Task<OAuthResult> HandleAsync(
        TokenRequest request,
        CancellationToken cancellationToken = default)
    {
        return request is RefreshTokenRequest refreshToken
            ? HandleAsync(refreshToken, cancellationToken)
            : Task.FromResult(OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest));
    }
}
