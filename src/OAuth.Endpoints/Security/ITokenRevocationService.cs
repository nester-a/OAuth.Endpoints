namespace OAuth.Endpoints.Security;

/// <summary>
/// Provides token revocation (RFC 7009) for the <c>/oauth/revoke</c> endpoint.
/// </summary>
public interface ITokenRevocationService
{
    /// <summary>
    /// Revokes a token on behalf of the authenticated client.
    /// Implementations should silently succeed for unknown tokens and for tokens issued to other clients.
    /// </summary>
    /// <param name="token">The token to revoke.</param>
    /// <param name="tokenTypeHint">Optional <c>token_type_hint</c> value supplied by the caller.</param>
    /// <param name="clientId">The authenticated client id.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// <see langword="true"/> when the token type is supported and the request was processed;
    /// <see langword="false"/> when the server does not support revoking this token type,
    /// which produces an <c>unsupported_token_type</c> error.
    /// </returns>
    Task<bool> RevokeAsync(
        string token,
        string? tokenTypeHint,
        string clientId,
        CancellationToken cancellationToken = default);
}
