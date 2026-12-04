using System.Security.Claims;

namespace OAuth.Endpoints.Security;

/// <summary>
/// Validates refresh tokens for the <c>refresh_token</c> grant.
/// </summary>
/// <remarks>
/// Issuance, storage, rotation, and revocation of refresh tokens are the host's responsibility.
/// </remarks>
public interface IRefreshTokenGrantValidator
{
    /// <summary>
    /// Validates a refresh token for a client.
    /// </summary>
    /// <param name="refreshToken">The refresh token to validate.</param>
    /// <param name="clientId">The authenticated client identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The subject principal, or <see langword="null"/> when the token is invalid.</returns>
    Task<ClaimsPrincipal?> ValidateAsync(
        string refreshToken,
        string clientId,
        CancellationToken cancellationToken = default);
}
