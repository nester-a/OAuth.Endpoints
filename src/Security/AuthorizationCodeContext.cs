using System.Security.Claims;

namespace OAuth.Endpoints.Security;

/// <summary>
/// Data required to issue an authorization code.
/// </summary>
/// <param name="Subject">The authenticated resource-owner identity.</param>
/// <param name="ClientId">The client that requested the code.</param>
/// <param name="RedirectUri">The redirect URI that must be used when redeeming the code.</param>
public sealed record AuthorizationCodeContext(
    ClaimsIdentity Subject,
    string ClientId,
    string RedirectUri);
