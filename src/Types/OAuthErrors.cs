namespace OAuth.Endpoints.Types;

internal static class OAuthErrors
{
    private const string errorUri = "https://www.rfc-editor.org/info/rfc6749/#section-5.2";
    public static readonly OAuthError InvalidRequest = new("invalid_request", 
                        "The request is missing a required parameter, includes an unsupported parameter value (other than grant type), repeats a parameter, includes multiple credentials, utilizes more than one mechanism for authenticating the client, or is otherwise malformed.",
                        errorUri);
    
    public static readonly OAuthError UnsupportedGrantType = new("unsupported_grant_type",
                        "The authorization grant type is not supported by the authorization server.",
                        errorUri);
}