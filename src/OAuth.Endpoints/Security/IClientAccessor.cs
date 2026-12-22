namespace OAuth.Endpoints.Security;

/// <summary>
/// Provides access to the OAuth client authenticated for the current request.
/// </summary>
public interface IClientAccessor
{
    /// <summary>
    /// Gets the authenticated client, or <see langword="null"/> when the request is not authenticated as a client.
    /// </summary>
    ClientPrincipal? Client { get; }
}
