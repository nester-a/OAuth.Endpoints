using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace OAuth.Endpoints.Http;

internal sealed class OAuthRedirectResult : IResult
{
    private readonly string location;

    public OAuthRedirectResult(string location)
    {
        this.location = location;
    }

    public Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.StatusCode = StatusCodes.Status302Found;
        httpContext.Response.Headers[HeaderNames.Location] = location;
        httpContext.Response.Headers[HeaderNames.CacheControl] = "no-store";
        httpContext.Response.Headers[HeaderNames.Pragma] = "no-cache";
        return Task.CompletedTask;
    }
}
