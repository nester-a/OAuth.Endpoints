namespace OAuth.Endpoints.Security;

/// <summary>
/// An authorization code service that can verify RFC 7636 PKCE code verifiers.
/// </summary>
/// <remarks>
/// The default <see cref="Services.InMemoryAuthorizationCodeService"/> implements this interface.
/// Custom <see cref="IAuthorizationCodeService"/> implementations must implement it when PKCE is
/// enabled with <see cref="OAuthEndpointsServicesBuilder.WithPkce"/>; otherwise mapping the OAuth
/// endpoints fails at startup.
/// </remarks>
public interface IPkceBoundAuthorizationCodeService
{
    /// <summary>
    /// Redeems an authorization code, verifying the RFC 7636 code verifier when the code was
    /// issued with a code challenge.
    /// </summary>
    /// <param name="code">The authorization code.</param>
    /// <param name="clientId">The client redeeming the code.</param>
    /// <param name="redirectUri">The redirect URI supplied in the token request.</param>
    /// <param name="codeVerifier">
    /// The <c>code_verifier</c> supplied in the token request, or <see langword="null"/> when the
    /// request does not contain one. Implementations must ignore the verifier when the code was
    /// issued without a challenge.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// The redeemed principal and granted resources, or <see langword="null"/> when the code is
    /// invalid, expired, already used, or the code verifier does not match.
    /// </returns>
    Task<AuthorizationCodeRedemption?> RedeemWithPkceAsync(
        string code,
        string clientId,
        string redirectUri,
        string? codeVerifier,
        CancellationToken cancellationToken = default);
}
