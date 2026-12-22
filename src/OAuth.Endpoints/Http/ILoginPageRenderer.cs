using Microsoft.AspNetCore.Http;

namespace OAuth.Endpoints.Http;

/// <summary>
/// Renders the interactive login page shown by the authorization endpoint.
/// </summary>
public interface ILoginPageRenderer
{
    /// <summary>
    /// Renders the login page for an authorization request.
    /// </summary>
    /// <param name="context">The current HTTP context.</param>
    /// <param name="request">The validated authorization request.</param>
    /// <param name="error">An optional error message to display.</param>
    /// <returns>A result that writes the login page.</returns>
    Task<IResult> RenderAsync(
        HttpContext context,
        AuthorizationRequest request,
        string? error);
}
