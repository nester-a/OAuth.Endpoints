using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace OAuth.Endpoints.Tests.Integration;

public sealed class TokenEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task ClientCredentials_ReturnsAccessToken()
    {
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string> { ["grant_type"] = "client_credentials" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;

        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("access_token").GetString()));
        Assert.Equal("Bearer", root.GetProperty("token_type").GetString());
        Assert.True(root.GetProperty("expires_in").GetInt64() > 0);
        Assert.False(root.TryGetProperty("refresh_token", out _));
    }

    [Fact]
    public async Task MissingAuthentication_ReturnsUnauthorized()
    {
        using var response = await PostFormAsync(
            credentials: null,
            new Dictionary<string, string> { ["grant_type"] = "client_credentials" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task InvalidCredentials_ReturnsUnauthorized()
    {
        using var response = await PostFormAsync(
            ("client", "wrong"),
            new Dictionary<string, string> { ["grant_type"] = "client_credentials" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MissingGrantType_DoesNotIssueToken()
    {
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string> { ["scope"] = "read" });

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("access_token", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UnknownGrantType_DoesNotIssueToken()
    {
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string> { ["grant_type"] = "password" });

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("access_token", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task JsonBody_DoesNotIssueToken()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = new StringContent(
                """{"grant_type":"client_credentials"}""",
                Encoding.UTF8,
                "application/json"),
        };
        request.Headers.Authorization = Basic("client", "secret");

        using var response = await client.SendAsync(request);

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("access_token", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetToken_ReturnsMethodNotAllowed()
    {
        using var response = await client.GetAsync("/oauth/token");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    private async Task<HttpResponseMessage> PostFormAsync(
        (string ClientId, string Secret)? credentials,
        IReadOnlyDictionary<string, string> formValues)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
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
        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{clientId}:{secret}"));
        return new AuthenticationHeaderValue("Basic", encoded);
    }
}
