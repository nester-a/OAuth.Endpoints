namespace OAuth.Endpoints.Http;

public abstract class OAuthResult : IResult
{
    internal OAuthResult() {}
    public Task ExecuteAsync(HttpContext httpContext)
    {
        throw new NotImplementedException();
    }
}