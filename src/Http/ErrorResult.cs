using OAuth.Endpoints.Types;

namespace OAuth.Endpoints.Http;

public class ErrorResult : OAuthResult
{
    private readonly OAuthError error;

    public ErrorResult(OAuthError error)
    {
        this.error = error;
    }
}