using System.Security.Claims;

namespace OAuth.Endpoints.Security;

public sealed record AuthorizationCodeContext(
    ClaimsIdentity Subject,
    string ClientId,
    string RedirectUri);
