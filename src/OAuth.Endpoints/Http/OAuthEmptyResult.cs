using Microsoft.Net.Http.Headers;

namespace OAuth.Endpoints.Http;

internal sealed class OAuthEmptyResult : IResult
{
    private readonly int statusCode;

    public OAuthEmptyResult(int statusCode)
    {
        this.statusCode = statusCode;
    }

    public Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.Headers[HeaderNames.CacheControl] = "no-store";
        httpContext.Response.Headers[HeaderNames.Pragma] = "no-cache";
        return Task.CompletedTask;
    }
}
