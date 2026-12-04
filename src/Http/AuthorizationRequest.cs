namespace OAuth.Endpoints.Http;

public sealed record AuthorizationRequest(
    string ClientId,
    string RedirectUri,
    string? State);
