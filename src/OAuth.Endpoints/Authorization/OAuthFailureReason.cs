using Microsoft.AspNetCore.Authorization;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Authorization;

/// <summary>
/// An authorization failure reason that carries an <see cref="OAuthError"/>.
/// </summary>
public class OAuthFailureReason : AuthorizationFailureReason
{
    /// <summary>
    /// Initializes a new instance of the <see cref="OAuthFailureReason"/> class.
    /// </summary>
    /// <param name="error">The OAuth error to return to the client.</param>
    /// <param name="handler">The handler that produced the failure.</param>
    /// <param name="message">An optional failure message.</param>
    public OAuthFailureReason(OAuthError error, IAuthorizationHandler handler, string? message = null) : base(handler, message ?? string.Empty)
    {
        Error = error;
    }

    /// <summary>
    /// Gets the OAuth error associated with the failure.
    /// </summary>
    public OAuthError Error { get; }
}
