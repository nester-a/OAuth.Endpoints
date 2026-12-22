using System.Security.Claims;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Services;

/// <summary>
/// Handles the legacy <c>password</c> grant.
/// </summary>
public class PasswordTokenRequestHandler : ITokenRequestHandler<PasswordRequest>
{
    private readonly IPasswordGrantValidator validator;
    private readonly IAccessTokenFactory tokenFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="PasswordTokenRequestHandler"/> class.
    /// </summary>
    /// <param name="validator">Validator for resource-owner credentials.</param>
    /// <param name="tokenFactory">Factory used to create access tokens.</param>
    public PasswordTokenRequestHandler(
        IPasswordGrantValidator validator,
        IAccessTokenFactory tokenFactory)
    {
        this.validator = validator;
        this.tokenFactory = tokenFactory;
    }

    /// <summary>
    /// Validates the resource-owner credentials and issues an access token.
    /// </summary>
    /// <param name="request">The password grant request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The token response, or <c>invalid_grant</c> when the credentials are invalid.</returns>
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
        return request is PasswordRequest password
            ? HandleAsync(password, cancellationToken)
            : Task.FromResult(OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest));
    }
}
