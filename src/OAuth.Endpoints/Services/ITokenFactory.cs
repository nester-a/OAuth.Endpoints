using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.BearerToken;

namespace OAuth.Endpoints.Services;

/// <summary>
/// Creates access tokens for authenticated clients and resource owners.
/// </summary>
public interface IAccessTokenFactory
{
    /// <summary>
    /// Creates an access token for the specified identity.
    /// </summary>
    /// <param name="owner">The client or resource-owner identity the token is issued for.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The token response, including an optional refresh token.</returns>
    Task<AccessTokenResponse> CreateTokenAsync(ClaimsIdentity owner, CancellationToken cancellationToken = default);
}
