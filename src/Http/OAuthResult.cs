using System.Collections.ObjectModel;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace OAuth.Endpoints.Http;

public class OAuthResult : IResult
{
    private readonly int statusCode;

    public IReadOnlyDictionary<string, object> Data { get; }
    public OAuthResult(Dictionary<string, object> data, int statusCode)
    {
        Data = new ReadOnlyDictionary<string, object>(new Dictionary<string, object>(data));
        this.statusCode = statusCode;
    }
    public Task ExecuteAsync(HttpContext httpContext)
    {
        var opt = httpContext.RequestServices.GetService<IOptions<JsonOptions>>()?.Value ?? new JsonOptions();
        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.Headers[HeaderNames.CacheControl] = "no-store";
        httpContext.Response.Headers[HeaderNames.Pragma] = "no-cache";
        return httpContext.Response.WriteAsJsonAsync(Data, opt.SerializerOptions, contentType: "application/json");
    }
}