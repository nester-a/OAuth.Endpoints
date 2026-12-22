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
    string RedirectUri)
{
    /// <summary>
    /// Gets the RFC 8707 resource indicators granted with the code.
    /// Empty when resource indicators are not enabled or were not requested.
    /// </summary>
    public IReadOnlyList<string> Resources { get; init; } = [];

    /// <summary>
    /// Gets the RFC 7636 PKCE code challenge bound to the code, or <see langword="null"/> when
    /// the code was issued without PKCE.
    /// </summary>
    public string? CodeChallenge { get; init; }

    /// <summary>
    /// Gets the RFC 7636 PKCE code challenge method bound to the code, or <see langword="null"/>
    /// when the code was issued without PKCE.
    /// </summary>
    public string? CodeChallengeMethod { get; init; }
}
