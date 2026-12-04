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
    string? State);
