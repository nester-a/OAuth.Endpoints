namespace OAuth.Endpoints.Security;

/// <summary>
/// Looks up and validates OAuth clients.
/// </summary>
public interface IClientPrincipalFactory
{
    /// <summary>
    /// Validates client credentials and returns the corresponding client principal.
    /// </summary>
    /// <param name="clientId">The client identifier.</param>
    /// <param name="clientSecret">The decoded client secret.</param>
    /// <param name="issuer">An optional issuer for the claims identity.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The authenticated client, or <see langword="null"/> when the credentials are invalid.</returns>
    Task<ClientPrincipal?> CreatePrincipal(string clientId, string clientSecret, string? issuer = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds a client by its identifier without validating a secret.
    /// </summary>
    /// <param name="clientId">The client identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The client, or <see langword="null"/> when no such client exists.</returns>
    Task<ClientPrincipal?> FindByIdAsync(string clientId, CancellationToken cancellationToken = default);
}
