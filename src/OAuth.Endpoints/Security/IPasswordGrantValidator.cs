using System.Security.Claims;

namespace OAuth.Endpoints.Security;

/// <summary>
/// Validates resource-owner credentials for the legacy <c>password</c> grant.
/// </summary>
public interface IPasswordGrantValidator
{
    /// <summary>
    /// Validates a username and password.
    /// </summary>
    /// <param name="username">The resource owner username.</param>
    /// <param name="password">The resource owner password.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The authenticated principal, or <see langword="null"/> when the credentials are invalid.</returns>
    Task<ClaimsPrincipal?> ValidateAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default);
}
