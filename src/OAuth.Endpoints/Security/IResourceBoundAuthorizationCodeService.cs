namespace OAuth.Endpoints.Security;

/// <summary>
/// An authorization code service that preserves the RFC 8707 resources granted with a code.
/// </summary>
/// <remarks>
/// The default <see cref="Services.InMemoryAuthorizationCodeService"/> implements this interface.
/// Custom <see cref="IAuthorizationCodeService"/> implementations should implement it as well when
/// RFC 8707 resource indicators are enabled; otherwise resources requested at the token endpoint
/// cannot be verified against the resources granted at the authorization endpoint.
/// </remarks>
public interface IResourceBoundAuthorizationCodeService
{
    /// <summary>
    /// Redeems an authorization code and returns the subject together with the granted resources.
    /// </summary>
    /// <param name="code">The authorization code.</param>
    /// <param name="clientId">The client redeeming the code.</param>
    /// <param name="redirectUri">The redirect URI supplied in the token request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// The redeemed principal and granted resources, or <see langword="null"/> when the code is
    /// invalid, expired, or was already used.
    /// </returns>
    Task<AuthorizationCodeRedemption?> RedeemWithResourcesAsync(
        string code,
        string clientId,
        string redirectUri,
        CancellationToken cancellationToken = default);
}
