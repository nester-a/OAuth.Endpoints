using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace OAuth.Endpoints.Tests.Integration;

public sealed class RevocationEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task MissingAuthentication_ReturnsInvalidClientChallenge()
    {
        using var response = await PostFormAsync(
            credentials: null,
            new Dictionary<string, string> { ["token"] = "some-token" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("invalid_client", await ReadErrorAsync(response));
        AssertChallenge(response);
    }

    [Fact]
    public async Task InvalidCredentials_ReturnsInvalidClientChallenge()
    {
        using var response = await PostFormAsync(
            ("client", "wrong"),
            new Dictionary<string, string> { ["token"] = "some-token" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("invalid_client", await ReadErrorAsync(response));
        AssertChallenge(response);
    }

    [Fact]
    public async Task JsonBody_ReturnsInvalidRequest()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/revoke")
        {
            Content = new StringContent(
                """{"token":"some-token"}""",
                Encoding.UTF8,
                "application/json"),
        };
        request.Headers.Authorization = Basic("client", "secret");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_request", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task MissingToken_ReturnsInvalidRequest()
    {
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string> { ["token_type_hint"] = "access_token" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_request", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task UnsupportedTokenTypeHint_ReturnsUnsupportedTokenType()
    {
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["token"] = "some-token",
                ["token_type_hint"] = "urn:example:token",
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        Assert.Equal("unsupported_token_type", root.GetProperty("error").GetString());
        Assert.Contains("rfc7009", root.GetProperty("error_uri").GetString());
    }

    [Fact]
    public async Task UnsupportedTokenTypeHint_ErrorDescription_IsLocalized()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/revoke")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["token"] = "some-token",
                ["token_type_hint"] = "urn:example:token",
            }),
        };
        request.Headers.Authorization = Basic("client", "secret");
        request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue("ru"));

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("unsupported_token_type", document.RootElement.GetProperty("error").GetString());
        Assert.Contains(
            "не поддерживает отзыв",
            document.RootElement.GetProperty("error_description").GetString());
    }

    [Fact]
    public async Task UnknownToken_ReturnsOkWithEmptyBody()
    {
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string> { ["token"] = "not-a-token" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(string.Empty, await response.Content.ReadAsStringAsync());
        Assert.Contains("no-store", response.Headers.GetValues("Cache-Control"));
        Assert.Contains("no-cache", response.Headers.GetValues("Pragma"));
    }

    [Fact]
    public async Task RevokeRefreshToken_MakesItUnusable()
    {
        var tokens = await GetPasswordGrantTokensAsync();

        using var revokeResponse = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["token"] = tokens.RefreshToken,
                ["token_type_hint"] = "refresh_token",
            });
        Assert.Equal(HttpStatusCode.OK, revokeResponse.StatusCode);

        using var refreshResponse = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = tokens.RefreshToken,
            },
            path: "/oauth/token");

        Assert.Equal(HttpStatusCode.BadRequest, refreshResponse.StatusCode);
        Assert.Equal("invalid_grant", await ReadErrorAsync(refreshResponse));

        using var introspectResponse = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string> { ["token"] = tokens.RefreshToken },
            path: "/oauth/introspect");
        using var document = JsonDocument.Parse(await introspectResponse.Content.ReadAsStringAsync());
        Assert.False(document.RootElement.GetProperty("active").GetBoolean());
    }

    [Fact]
    public async Task RevokeAccessToken_DeactivatesIt()
    {
        var tokens = await GetPasswordGrantTokensAsync();

        using var revokeResponse = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["token"] = tokens.AccessToken,
                ["token_type_hint"] = "access_token",
            });
        Assert.Equal(HttpStatusCode.OK, revokeResponse.StatusCode);

        using var introspectResponse = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string> { ["token"] = tokens.AccessToken },
            path: "/oauth/introspect");
        using var document = JsonDocument.Parse(await introspectResponse.Content.ReadAsStringAsync());
        Assert.False(document.RootElement.GetProperty("active").GetBoolean());
    }

    [Fact]
    public async Task Get_ReturnsMethodNotAllowed()
    {
        using var response = await client.GetAsync("/oauth/revoke");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    private async Task<Tokens> GetPasswordGrantTokensAsync()
    {
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["username"] = "alice",
                ["password"] = "password",
            },
            path: "/oauth/token");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        return new Tokens(
            root.GetProperty("access_token").GetString()!,
            root.GetProperty("refresh_token").GetString()!);
    }

    private async Task<HttpResponseMessage> PostFormAsync(
        (string ClientId, string Secret)? credentials,
        IReadOnlyDictionary<string, string> formValues,
        string path = "/oauth/revoke")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new FormUrlEncodedContent(formValues),
        };

        if (credentials is { } value)
        {
            request.Headers.Authorization = Basic(value.ClientId, value.Secret);
        }

        return await client.SendAsync(request);
    }

    private static AuthenticationHeaderValue Basic(string clientId, string secret)
    {
        var value = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{clientId}:{secret}"));
        return new AuthenticationHeaderValue("Basic", value);
    }

    private static void AssertChallenge(HttpResponseMessage response)
    {
        Assert.True(response.Headers.TryGetValues("WWW-Authenticate", out var values));
        Assert.Contains("Basic realm=\"oauth\"", values);
    }

    private static async Task<string?> ReadErrorAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("error").GetString();
    }

    private sealed record Tokens(string AccessToken, string RefreshToken);
}
