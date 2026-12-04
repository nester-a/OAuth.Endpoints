using System.Text.Json;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;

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
    public async Task CreateIntrospectionResult_Active_WritesMetadata()
    {
        var result = OAuthResultsFactory.CreateIntrospectionResult(new TokenIntrospectionResult
        {
            Scope = "read write",
            ClientId = "client",
            Username = "alice",
            TokenType = "Bearer",
            Exp = 200,
            Iat = 100,
            Nbf = 90,
            Sub = "alice",
            Audience = ["https://api.example"],
            Issuer = "https://issuer.example",
            Jti = "token-id",
        });

        var (statusCode, body) = await ExecuteAsync(result);

        Assert.Equal(StatusCodes.Status200OK, statusCode);
        Assert.True(body.RootElement.GetProperty("active").GetBoolean());
        Assert.Equal("read write", body.RootElement.GetProperty("scope").GetString());
        Assert.Equal("client", body.RootElement.GetProperty("client_id").GetString());
        Assert.Equal("alice", body.RootElement.GetProperty("username").GetString());
        Assert.Equal("Bearer", body.RootElement.GetProperty("token_type").GetString());
        Assert.Equal(200, body.RootElement.GetProperty("exp").GetInt64());
        Assert.Equal(100, body.RootElement.GetProperty("iat").GetInt64());
        Assert.Equal(90, body.RootElement.GetProperty("nbf").GetInt64());
        Assert.Equal("alice", body.RootElement.GetProperty("sub").GetString());
        Assert.Equal("https://api.example", body.RootElement.GetProperty("aud")[0].GetString());
        Assert.Equal("https://issuer.example", body.RootElement.GetProperty("iss").GetString());
        Assert.Equal("token-id", body.RootElement.GetProperty("jti").GetString());
    }

    [Fact]
    public async Task CreateIntrospectionResult_Null_ReturnsInactive()
    {
        var result = OAuthResultsFactory.CreateIntrospectionResult(null);

        var (statusCode, body) = await ExecuteAsync(result);

        Assert.Equal(StatusCodes.Status200OK, statusCode);
        Assert.False(body.RootElement.GetProperty("active").GetBoolean());
        Assert.False(body.RootElement.TryGetProperty("client_id", out _));
    }

    [Fact]
    public async Task CreateIntrospectionResult_Inactive_OmitsMetadata()
    {
        var result = OAuthResultsFactory.CreateIntrospectionResult(new TokenIntrospectionResult
        {
            Active = false,
            ClientId = "client",
            Sub = "alice",
        });

        var (_, body) = await ExecuteAsync(result);

        Assert.False(body.RootElement.GetProperty("active").GetBoolean());
        Assert.False(body.RootElement.TryGetProperty("client_id", out _));
        Assert.False(body.RootElement.TryGetProperty("sub", out _));
    }

    [Fact]
    public async Task CreateEmptyResult_SetsStatusAndHeaders()
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().BuildServiceProvider(),
        };
        context.Response.Body = new MemoryStream();

        await OAuthResultsFactory.CreateEmptyResult().ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal("no-store", context.Response.Headers["Cache-Control"].ToString());
        Assert.Equal("no-cache", context.Response.Headers["Pragma"].ToString());
        Assert.Equal(0, context.Response.Body.Length);
    }

    [Fact]
    public void Data_IsReadOnlyAndDefensivelyCopied()    {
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
