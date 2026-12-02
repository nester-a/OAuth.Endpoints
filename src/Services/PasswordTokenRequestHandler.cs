using System.Security.Claims;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Services;

public class PasswordTokenRequestHandler : ITokenRequestHandler<PasswordRequest>
{
    private readonly IPasswordGrantValidator validator;
    private readonly IAccessTokenFactory tokenFactory;

    public PasswordTokenRequestHandler(
        IPasswordGrantValidator validator,
        IAccessTokenFactory tokenFactory)
    {
        this.validator = validator;
        this.tokenFactory = tokenFactory;
    }

    public async Task<OAuthResult> HandleAsync(
        PasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var principal = await validator
            .ValidateAsync(request.Username, request.Password, cancellationToken)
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
        return request is PasswordRequest password
            ? HandleAsync(password, cancellationToken)
            : Task.FromResult(OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest));
    }
}
