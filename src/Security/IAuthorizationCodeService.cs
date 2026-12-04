using System.Security.Claims;

namespace OAuth.Endpoints.Security;

/// <summary>
/// Issues and redeems one-time authorization codes used by the <c>authorization_code</c> grant.
/// </summary>
public interface IAuthorizationCodeService
{
    /// <summary>
    /// Issues a new authorization code for a client and authenticated subject.
    /// </summary>
    /// <param name="context">The subject, client, and redirect URI bound to the code.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The issued authorization code.</returns>
    Task<string> IssueAsync(
        AuthorizationCodeContext context,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Redeems an authorization code and returns the subject it was issued for.
    /// </summary>
    /// <param name="code">The authorization code.</param>
    /// <param name="clientId">The client redeeming the code.</param>
    /// <param name="redirectUri">The redirect URI supplied in the token request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The subject principal, or <see langword="null"/> when the code is invalid.</returns>
    Task<ClaimsPrincipal?> RedeemAsync(
        string code,
        string clientId,
        string redirectUri,
        CancellationToken cancellationToken = default);
}
