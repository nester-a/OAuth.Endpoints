using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Tests.Integration;

public sealed class IntrospectionEndpointTests(WebApplicationFactory<Program> factory)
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
        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/introspect")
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
    public async Task UnknownToken_ReturnsInactive()
    {
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["token"] = "not-a-token",
                ["token_type_hint"] = "access_token",
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("no-store", response.Headers.GetValues("Cache-Control"));
        Assert.Contains("no-cache", response.Headers.GetValues("Pragma"));

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        Assert.False(root.GetProperty("active").GetBoolean());
        Assert.False(root.TryGetProperty("client_id", out _));
    }

    [Fact]
    public async Task ActiveAccessToken_ReturnsMetadata()
    {
        var tokens = await GetPasswordGrantTokensAsync();

        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["token"] = tokens.AccessToken,
                ["token_type_hint"] = "access_token",
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        Assert.True(root.GetProperty("active").GetBoolean());
        Assert.Equal("client", root.GetProperty("client_id").GetString());
        Assert.Equal("alice", root.GetProperty("username").GetString());
        Assert.Equal("Bearer", root.GetProperty("token_type").GetString());
        Assert.Equal("alice", root.GetProperty("sub").GetString());
        Assert.Equal("oauth-endpoints-sample", root.GetProperty("iss").GetString());
        Assert.Equal("oauth-endpoints-sample", root.GetProperty("aud")[0].GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("jti").GetString()));
        Assert.True(root.GetProperty("iat").GetInt64() > 0);
        Assert.True(root.GetProperty("exp").GetInt64() > root.GetProperty("iat").GetInt64());
    }

    [Fact]
    public async Task ActiveRefreshToken_ReturnsMetadata()
    {
        var tokens = await GetPasswordGrantTokensAsync();

        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["token"] = tokens.RefreshToken,
                ["token_type_hint"] = "refresh_token",
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        Assert.True(root.GetProperty("active").GetBoolean());
        Assert.Equal("client", root.GetProperty("client_id").GetString());
        Assert.Equal("alice", root.GetProperty("username").GetString());
        Assert.Equal("refresh_token", root.GetProperty("token_type").GetString());
    }

    [Fact]
    public async Task UnknownTokenTypeHint_IsIgnored()
    {
        var tokens = await GetPasswordGrantTokensAsync();

        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["token"] = tokens.AccessToken,
                ["token_type_hint"] = "urn:example:token",
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(document.RootElement.GetProperty("active").GetBoolean());
    }

    [Fact]
    public async Task TokenOfAnotherClient_ReturnsInactive()
    {
        using var twoClientsFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IClientPrincipalFactory>();
                services.AddSingleton<IClientPrincipalFactory, TwoClientFactory>();
            });
        });
        using var twoClients = twoClientsFactory.CreateClient();
        var tokens = await GetPasswordGrantTokensAsync(twoClients);

        using var response = await PostFormAsync(
            ("other", "other-secret"),
            new Dictionary<string, string> { ["token"] = tokens.AccessToken },
            twoClients);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(document.RootElement.GetProperty("active").GetBoolean());
    }

    [Fact]
    public async Task Get_ReturnsMethodNotAllowed()
    {
        using var response = await client.GetAsync("/oauth/introspect");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    private async Task<Tokens> GetPasswordGrantTokensAsync(HttpClient? httpClient = null)
    {
        var http = httpClient ?? client;
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["username"] = "alice",
                ["password"] = "password",
            },
            http,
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
        HttpClient? httpClient = null,
        string path = "/oauth/introspect")
    {
        var http = httpClient ?? client;
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new FormUrlEncodedContent(formValues),
        };

        if (credentials is { } value)
        {
            request.Headers.Authorization = Basic(value.ClientId, value.Secret);
        }

        return await http.SendAsync(request);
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

    private sealed class TwoClientFactory : IClientPrincipalFactory
    {
        private static readonly HashSet<string> Grants = new(StringComparer.Ordinal)
        {
            "client_credentials",
            "password",
            "refresh_token",
            "authorization_code",
        };

        public Task<ClientPrincipal?> CreatePrincipal(
            string clientId,
            string clientSecret,
            string? issuer = null,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var valid = (clientId, clientSecret) switch
            {
                ("client", "secret") => true,
                ("other", "other-secret") => true,
                _ => false,
            };

            return Task.FromResult(valid ? Create(clientId) : null);
        }

        public Task<ClientPrincipal?> FindByIdAsync(
            string clientId,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(clientId is "client" or "other" ? Create(clientId) : null);
        }

        private static ClientPrincipal Create(string clientId)
        {
            return new ClientPrincipal(
                new ClientIdentity(clientId),
                new HashSet<string>(Grants, StringComparer.Ordinal),
                redirectUris: null);
        }
    }
}
