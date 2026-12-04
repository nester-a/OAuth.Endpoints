namespace OAuth.Endpoints.Security;

/// <summary>
/// Provides token introspection (RFC 7662) for the <c>/oauth/introspect</c> endpoint.
/// </summary>
public interface ITokenIntrospectionService
{
    /// <summary>
    /// Inspects a token on behalf of the authenticated client.
    /// </summary>
    /// <param name="token">The token to inspect.</param>
    /// <param name="tokenTypeHint">Optional <c>token_type_hint</c> value supplied by the caller.</param>
    /// <param name="clientId">The authenticated client id; implementations should not expose tokens issued to other clients.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Active token metadata, or <see langword="null"/> when the token is unknown, expired or not owned by the client.</returns>
    Task<TokenIntrospectionResult?> IntrospectAsync(
        string token,
        string? tokenTypeHint,
        string clientId,
        CancellationToken cancellationToken = default);
}
