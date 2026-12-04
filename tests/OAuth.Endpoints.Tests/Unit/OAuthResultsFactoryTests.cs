using System.Text.Json;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class OAuthResultsFactoryTests
{
    [Fact]
    public async Task CreateTokenResult_WritesExpectedBody()
    {
        var result = OAuthResultsFactory.CreateTokenResult(new AccessTokenResponse
        {
            AccessToken = "access-token",
            ExpiresIn = 60,
            RefreshToken = string.Empty,
        });

        var (statusCode, body) = await ExecuteAsync(result);

        Assert.Equal(StatusCodes.Status200OK, statusCode);
        Assert.Equal("access-token", body.RootElement.GetProperty("access_token").GetString());
        Assert.Equal(60, body.RootElement.GetProperty("expires_in").GetInt64());
        Assert.Equal("Bearer", body.RootElement.GetProperty("token_type").GetString());
        Assert.False(body.RootElement.TryGetProperty("refresh_token", out _));
    }

    [Fact]
    public async Task CreateTokenResult_IncludesRefreshTokenWhenPresent()
    {
        var result = OAuthResultsFactory.CreateTokenResult(new AccessTokenResponse
        {
            AccessToken = "access-token",
            ExpiresIn = 60,
            RefreshToken = "refresh-token",
        });

        var (_, body) = await ExecuteAsync(result);

        Assert.Equal("refresh-token", body.RootElement.GetProperty("refresh_token").GetString());
    }

    [Fact]
    public async Task CreateError_WritesExpectedBody()
    {
        var result = OAuthResultsFactory.CreteError(new OAuthError(
            "invalid_request",
            "The request is invalid.",
            "https://example.test/error"));

        var (statusCode, body) = await ExecuteAsync(result);

        Assert.Equal(StatusCodes.Status400BadRequest, statusCode);
        Assert.Equal("invalid_request", body.RootElement.GetProperty("error").GetString());
        Assert.Equal("The request is invalid.", body.RootElement.GetProperty("error_description").GetString());
        Assert.Equal("https://example.test/error", body.RootElement.GetProperty("error_uri").GetString());
    }

    [Fact]
    public void Data_IsReadOnlyAndDefensivelyCopied()
    {
        var source = new Dictionary<string, object> { ["error"] = "invalid_request" };
        var result = new OAuthResult(source, StatusCodes.Status400BadRequest);

        source["error"] = "changed";

        Assert.Equal("invalid_request", result.Data["error"]);
        var mutable = Assert.IsAssignableFrom<IDictionary<string, object>>(result.Data);
        Assert.Throws<NotSupportedException>(() => mutable["new"] = "value");
    }

    [Fact]
    public async Task ExecuteAsync_SetsNoStoreHeaders()
    {
        var result = OAuthResultsFactory.CreteError(new OAuthError("invalid_request"));
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().BuildServiceProvider(),
        };
        context.Response.Body = new MemoryStream();

        await result.ExecuteAsync(context);

        Assert.Equal("no-store", context.Response.Headers["Cache-Control"].ToString());
        Assert.Equal("no-cache", context.Response.Headers["Pragma"].ToString());
    }

    [Fact]
    public async Task CreateError_WithExplicitStatusCode_UsesIt()
    {
        var result = OAuthResultsFactory.CreteError(
            new OAuthError("invalid_client"),
            StatusCodes.Status401Unauthorized);

        var (statusCode, body) = await ExecuteAsync(result);

        Assert.Equal(StatusCodes.Status401Unauthorized, statusCode);
        Assert.Equal("invalid_client", body.RootElement.GetProperty("error").GetString());
    }

    private static async Task<(int StatusCode, JsonDocument Body)> ExecuteAsync(OAuthResult result)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().BuildServiceProvider(),
        };
        context.Response.Body = new MemoryStream();

        await result.ExecuteAsync(context);

        context.Response.Body.Position = 0;
        return (context.Response.StatusCode, await JsonDocument.ParseAsync(context.Response.Body));
    }
}
