namespace OAuth.Endpoints.Http;

/// <summary>
/// Represents an OAuth error code with an optional description and documentation URI.
/// </summary>
public class OAuthError
{
    /// <summary>
    /// Initializes a new instance of the <see cref="OAuthError"/> class.
    /// </summary>
    /// <param name="error">The OAuth error code, for example <c>invalid_request</c>.</param>
    /// <param name="errorDescription">An optional human-readable description of the error.</param>
    /// <param name="errorUri">An optional URI that provides more information about the error.</param>
    public OAuthError(string error, string? errorDescription = null, string? errorUri = null)
    {
        Error = error;
        ErrorDescription = errorDescription;
        ErrorUri = errorUri;
    }

    /// <summary>
    /// Gets the OAuth error code.
    /// </summary>
    public string Error { get; }

    /// <summary>
    /// Gets the optional human-readable error description.
    /// </summary>
    public string? ErrorDescription { get; }

    /// <summary>
    /// Gets the optional URI that provides more information about the error.
    /// </summary>
    public string? ErrorUri { get; }
}
