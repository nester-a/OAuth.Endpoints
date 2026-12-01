namespace OAuth.Endpoints.Http;

public class OAuthError
{
    public OAuthError(string error, string? errorDescription = null, string? errorUri = null)
    {
        Error = error;
        ErrorDescription = errorDescription;
        ErrorUri = errorUri;
    }

    public string Error { get; }
    public string? ErrorDescription { get; }
    public string? ErrorUri { get; }
}