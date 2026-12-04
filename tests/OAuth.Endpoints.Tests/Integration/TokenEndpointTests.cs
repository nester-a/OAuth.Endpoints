using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OAuth.Endpoints.Security;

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
        Assert.Contains("no-store", response.Headers.GetValues("Cache-Control"));
        Assert.Contains("no-cache", response.Headers.GetValues("Pragma"));

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;

        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("access_token").GetString()));
        Assert.Equal("Bearer", root.GetProperty("token_type").GetString());
        Assert.True(root.GetProperty("expires_in").GetInt64() > 0);
        Assert.False(root.TryGetProperty("refresh_token", out _));
    }

    [Fact]
    public async Task MissingAuthentication_ReturnsInvalidClientChallenge()
    {
        using var response = await PostFormAsync(
            credentials: null,
            new Dictionary<string, string> { ["grant_type"] = "client_credentials" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("invalid_client", await ReadErrorAsync(response));
        AssertChallenge(response);
    }

    [Fact]
    public async Task InvalidCredentials_ReturnsInvalidClientChallenge()
    {
        using var response = await PostFormAsync(
            ("client", "wrong"),
            new Dictionary<string, string> { ["grant_type"] = "client_credentials" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("invalid_client", await ReadErrorAsync(response));
        AssertChallenge(response);
        Assert.Contains("no-store", response.Headers.GetValues("Cache-Control"));
        Assert.Contains("no-cache", response.Headers.GetValues("Pragma"));
    }

    [Fact]
    public async Task BasicCredentials_AreFormUrlDecoded()
    {
        using var decodingFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IClientPrincipalFactory>();
                services.AddSingleton<IClientPrincipalFactory, FormEncodedClientFactory>();
            });
        });
        using var decodingClient = decodingFactory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = new FormUrlEncodedContent(
                new Dictionary<string, string> { ["grant_type"] = "client_credentials" }),
        };
        request.Headers.Authorization = BasicFromRaw("client+id:p%3Ass+word");

        using var response = await decodingClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task MissingGrantType_ReturnsInvalidRequest()
    {
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string> { ["scope"] = "read" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_request", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task UnknownGrantType_ReturnsUnsupportedGrantType()
    {
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string> { ["grant_type"] = "implicit" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("unsupported_grant_type", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task KnownGrantTypeNotAllowedForClient_ReturnsUnauthorizedClient()
    {
        using var limitedFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IClientPrincipalFactory>();
                services.AddSingleton<IClientPrincipalFactory>(
                    new ClientAllowedGrants("password"));
            });
        });
        using var limitedClient = limitedFactory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = new FormUrlEncodedContent(
                new Dictionary<string, string> { ["grant_type"] = "client_credentials" }),
        };
        request.Headers.Authorization = Basic("client", "secret");

        using var response = await limitedClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("unauthorized_client", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task JsonBody_ReturnsInvalidRequest()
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

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_request", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task PasswordGrant_ReturnsAccessToken()
    {
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["username"] = "alice",
                ["password"] = "password",
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(string.IsNullOrWhiteSpace(
            document.RootElement.GetProperty("access_token").GetString()));
    }

    [Fact]
    public async Task PasswordGrant_InvalidPassword_ReturnsInvalidGrant()
    {
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["username"] = "alice",
                ["password"] = "wrong",
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_grant", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task PasswordGrant_MissingUsername_ReturnsInvalidRequest()
    {
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["password"] = "password",
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_request", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task PasswordGrant_NotAllowedForClient_ReturnsUnauthorizedClient()
    {
        using var limitedFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IClientPrincipalFactory>();
                services.AddSingleton<IClientPrincipalFactory>(
                    new ClientAllowedGrants("client_credentials"));
            });
        });
        using var limitedClient = limitedFactory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["username"] = "alice",
                ["password"] = "password",
            }),
        };
        request.Headers.Authorization = Basic("client", "secret");

        using var response = await limitedClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("unauthorized_client", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task RefreshTokenGrant_ReturnsAccessToken()
    {
        var refreshToken = await GetRefreshTokenAsync();

        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = refreshToken,
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("access_token").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("refresh_token").GetString()));
    }

    [Fact]
    public async Task RefreshTokenGrant_ReusingToken_ReturnsInvalidGrant()
    {
        var refreshToken = await GetRefreshTokenAsync();

        using var firstResponse = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = refreshToken,
            });
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        using var secondResponse = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = refreshToken,
            });

        Assert.Equal(HttpStatusCode.BadRequest, secondResponse.StatusCode);
        Assert.Equal("invalid_grant", await ReadErrorAsync(secondResponse));
    }

    [Fact]
    public async Task RefreshTokenGrant_InvalidToken_ReturnsInvalidGrant()
    {
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = "not-a-token",
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_grant", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task RefreshTokenGrant_MissingToken_ReturnsInvalidRequest()
    {
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string> { ["grant_type"] = "refresh_token" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_request", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task RefreshTokenGrant_NotAllowedForClient_ReturnsUnauthorizedClient()
    {
        using var limitedFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IClientPrincipalFactory>();
                services.AddSingleton<IClientPrincipalFactory>(
                    new ClientAllowedGrants("client_credentials"));
            });
        });
        using var limitedClient = limitedFactory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = "not-a-token",
            }),
        };
        request.Headers.Authorization = Basic("client", "secret");

        using var response = await limitedClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("unauthorized_client", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task GetToken_ReturnsMethodNotAllowed()
    {
        using var response = await client.GetAsync("/oauth/token");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    private async Task<string> GetRefreshTokenAsync()
    {
        using var response = await PostFormAsync(
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["username"] = "alice",
                ["password"] = "password",
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("refresh_token").GetString()!;
    }

    [Fact]
    public async Task InvalidGrant_ErrorDescription_IsLocalized()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["username"] = "alice",
                ["password"] = "wrong",
            }),
        };
        request.Headers.Authorization = Basic("client", "secret");
        request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue("ru"));

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("invalid_grant", document.RootElement.GetProperty("error").GetString());
        Assert.Contains(
            "Предоставленный grant",
            document.RootElement.GetProperty("error_description").GetString());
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

    private static async Task<string?> ReadErrorAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.TryGetProperty("error", out var error)
            ? error.GetString()
            : null;
    }

    private static void AssertChallenge(HttpResponseMessage response)
    {
        var challenge = Assert.Single(response.Headers.WwwAuthenticate);
        Assert.Equal("Basic", challenge.Scheme);
        Assert.NotNull(challenge.Parameter);
        Assert.Contains("realm=\"oauth\"", challenge.Parameter);
    }

    private static AuthenticationHeaderValue Basic(string clientId, string secret) =>
        BasicFromRaw($"{clientId}:{secret}");

    private static AuthenticationHeaderValue BasicFromRaw(string rawCredentials) =>
        new("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(rawCredentials)));

    private sealed class FormEncodedClientFactory : IClientPrincipalFactory
    {
        public Task<ClientPrincipal?> CreatePrincipal(
            string clientId,
            string clientSecret,
            string? issuer = null,
            CancellationToken cancellationToken = default)
        {
            var principal = clientId == "client id" && clientSecret == "p:ss word"
                ? Create(clientId)
                : null;

            return Task.FromResult(principal);
        }

        public Task<ClientPrincipal?> FindByIdAsync(
            string clientId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(clientId == "client id" ? Create(clientId) : null);
        }

        private static ClientPrincipal Create(string clientId)
        {
            return new ClientPrincipal(
                new ClientIdentity(clientId),
                new HashSet<string>(StringComparer.Ordinal) { "client_credentials" },
                redirectUris: null);
        }
    }

    private sealed class ClientAllowedGrants(string grantType) : IClientPrincipalFactory
    {
        public Task<ClientPrincipal?> CreatePrincipal(
            string clientId,
            string clientSecret,
            string? issuer = null,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<ClientPrincipal?>(Create(clientId));
        }

        public Task<ClientPrincipal?> FindByIdAsync(
            string clientId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<ClientPrincipal?>(Create(clientId));
        }

        private ClientPrincipal Create(string clientId)
        {
            return new ClientPrincipal(
                new ClientIdentity(clientId),
                new HashSet<string>(StringComparer.Ordinal) { grantType },
                redirectUris: null);
        }
    }
}
