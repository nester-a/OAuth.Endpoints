using System.Security.Claims;

namespace OAuth.Endpoints.Security;

/// <summary>
/// The result of redeeming an authorization code that may be bound to RFC 8707 resources.
/// </summary>
/// <param name="Principal">The subject principal the code was issued for.</param>
/// <param name="Resources">The resource indicators granted with the code.</param>
public sealed record AuthorizationCodeRedemption(
    ClaimsPrincipal Principal,
    IReadOnlyList<string> Resources);
