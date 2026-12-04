using System.Collections.ObjectModel;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace OAuth.Endpoints.Http;

/// <summary>
/// An OAuth response that serializes a flat data dictionary as JSON and disables caching.
/// </summary>
public class OAuthResult : IResult
{
    private readonly int statusCode;

    /// <summary>
    /// Gets the response body data.
    /// </summary>
    /// <remarks>
    /// The dictionary is a read-only copy created when the result is constructed.
    /// </remarks>
    public IReadOnlyDictionary<string, object> Data { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="OAuthResult"/> class.
    /// </summary>
    /// <param name="data">The response body data.</param>
    /// <param name="statusCode">The HTTP status code.</param>
    /// <exception cref="ArgumentNullException"><paramref name="data"/> is <see langword="null"/>.</exception>
    public OAuthResult(Dictionary<string, object> data, int statusCode)
    {
        Data = new ReadOnlyDictionary<string, object>(new Dictionary<string, object>(data));
        this.statusCode = statusCode;
    }

    /// <summary>
    /// Writes the JSON response and sets the no-store cache headers.
    /// </summary>
    /// <param name="httpContext">The current HTTP context.</param>
    /// <returns>A task that completes when the response has been written.</returns>
    public Task ExecuteAsync(HttpContext httpContext)
    {
        var opt = httpContext.RequestServices.GetService<IOptions<JsonOptions>>()?.Value ?? new JsonOptions();
        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.Headers[HeaderNames.CacheControl] = "no-store";
        httpContext.Response.Headers[HeaderNames.Pragma] = "no-cache";
        return httpContext.Response.WriteAsJsonAsync(Data, opt.SerializerOptions, contentType: "application/json");
    }
}
