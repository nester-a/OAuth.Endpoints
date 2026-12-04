namespace OAuth.Endpoints.Http;

internal static class OAuthErrors
{
    private const string errorUri = "https://www.rfc-editor.org/info/rfc6749/#section-5.2";
    public static readonly OAuthError InvalidRequest = new("invalid_request", 
                        "The request is missing a required parameter, includes an unsupported parameter value (other than grant type), repeats a parameter, includes multiple credentials, utilizes more than one mechanism for authenticating the client, or is otherwise malformed.",
                        errorUri);
    
    public static readonly OAuthError UnsupportedGrantType = new("unsupported_grant_type",
                        "The authorization grant type is not supported by the authorization server.",
                        errorUri);
    
    public static readonly OAuthError InvalidClient = new("invalid_client",
                        "Client authentication failed (e.g., unknown client, no client authentication included, or unsupported authentication method).",
                        errorUri);

    public static readonly OAuthError InvalidGrant = new("invalid_grant",
                        "The provided authorization grant (e.g., authorization code, resource owner credentials) or refresh token is invalid, expired, revoked, does not match the redirection URI used in the authorization request, or was issued to another client.",
                        errorUri);

    public static readonly OAuthError UnauthorizedClient = new("unauthorized_client",
                        "The authenticated client is not authorized to use this authorization grant type.",
                        errorUri);

    public static readonly OAuthError UnsupportedResponseType = new("unsupported_response_type",
                        "The authorization server does not support obtaining an authorization code using this method.",
                        errorUri);

    public static readonly OAuthError AccessDenied = new("access_denied",
                        "The resource owner or authorization server denied the request.",
                        errorUri);
}