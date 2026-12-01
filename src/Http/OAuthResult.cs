using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace OAuth.Endpoints.Http;

public class OAuthResult : IResult
{
    private readonly int statusCode;

    [JsonExtensionData]
    public Dictionary<string, object> Data { get; }
    public OAuthResult(Dictionary<string, object> data, int statusCode)
    {
        Data = data;
        this.statusCode = statusCode;
    }
    public Task ExecuteAsync(HttpContext httpContext)
    {
        var opt = httpContext.RequestServices.GetService<IOptions<JsonOptions>>()?.Value ?? new JsonOptions();
        httpContext.Response.StatusCode = statusCode;
        return httpContext.Response.WriteAsJsonAsync<object>(this, opt.SerializerOptions, contentType: "application/json");
    }
}