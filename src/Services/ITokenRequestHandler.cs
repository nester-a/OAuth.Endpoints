using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Services;

/// <summary>
/// Handles a token request for a specific grant type.
/// </summary>
public interface ITokenRequestHandler
{
    /// <summary>
    /// Handles a token request.
    /// </summary>
    /// <param name="request">The bound token request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The OAuth token or error response.</returns>
    Task<OAuthResult> HandleAsync(TokenRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Handles a strongly typed token request.
/// </summary>
/// <typeparam name="T">The token request type handled by this instance.</typeparam>
public interface ITokenRequestHandler<in T> : ITokenRequestHandler where T : TokenRequest
{
    /// <summary>
    /// Handles a token request.
    /// </summary>
    /// <param name="request">The bound token request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The OAuth token or error response.</returns>
    Task<OAuthResult> HandleAsync(T request, CancellationToken cancellationToken = default);
}
