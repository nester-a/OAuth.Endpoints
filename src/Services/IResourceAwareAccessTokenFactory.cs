using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.BearerToken;

namespace OAuth.Endpoints.Services;

/// <summary>
/// Creates access tokens restricted to the RFC 8707 resources requested by the client.
/// </summary>
/// <remarks>
/// Register an implementation together with <see cref="IAccessTokenFactory"/> when RFC 8707
/// resource indicators are enabled. The library calls this interface only when the request
/// contains at least one <c>resource</c> parameter.
/// </remarks>
public interface IResourceAwareAccessTokenFactory
{
    /// <summary>
    /// Creates an access token for the specified identity and resource indicators.
    /// </summary>
    /// <param name="owner">The client or resource-owner identity the token is issued for.</param>
    /// <param name="resources">The validated resource indicators requested by the client.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The token response, including an optional refresh token.</returns>
    Task<AccessTokenResponse> CreateTokenAsync(
        ClaimsIdentity owner,
        IReadOnlyList<string> resources,
        CancellationToken cancellationToken = default);
}
