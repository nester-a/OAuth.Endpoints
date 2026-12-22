namespace OAuth.Endpoints.Http;

/// <summary>
/// Validated parameters of an authorization request.
/// </summary>
/// <param name="ClientId">The requesting client identifier.</param>
/// <param name="RedirectUri">The validated redirect URI.</param>
/// <param name="State">The optional state value that must be echoed back to the client.</param>
public sealed record AuthorizationRequest(
    string ClientId,
    string RedirectUri,
    string? State)
{
    /// <summary>
    /// Gets the RFC 8707 resource indicators requested by the client.
    /// Empty when resource indicators are not enabled or were not requested.
    /// </summary>
    public IReadOnlyList<string> Resources { get; init; } = [];

    /// <summary>
    /// Gets the RFC 7636 PKCE code challenge, or <see langword="null"/> when PKCE was not requested.
    /// </summary>
    public string? CodeChallenge { get; init; }

    /// <summary>
    /// Gets the RFC 7636 PKCE code challenge method, or <see langword="null"/> when PKCE was not requested.
    /// </summary>
    public string? CodeChallengeMethod { get; init; }
}
