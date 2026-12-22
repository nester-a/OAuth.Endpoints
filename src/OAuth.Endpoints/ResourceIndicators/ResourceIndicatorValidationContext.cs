namespace OAuth.Endpoints;

/// <summary>
/// Describes the resource indicators requested by a client.
/// </summary>
/// <param name="ClientId">The authenticated client identifier.</param>
/// <param name="GrantType">
/// The grant type of the token request, or <c>authorization_code</c> for an authorization request.
/// </param>
/// <param name="Resources">The resource indicators after parsing and duplicate removal.</param>
public sealed record ResourceIndicatorValidationContext(
    string ClientId,
    string? GrantType,
    IReadOnlyList<string> Resources);
