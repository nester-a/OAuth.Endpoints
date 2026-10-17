namespace OAuth.Endpoints.Http;

public abstract class OAuthResult : IResult
{
    public Task ExecuteAsync(HttpContext httpContext)
    {
        throw new NotImplementedException();
    }
}