using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Tests.Integration;

public sealed class AuthorizationEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string ClientId = "client";
    private const string RedirectUri = "http://127.0.0.1:5199/callback";
    private const string State = "state-123";

    private readonly HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
    });

    [Fact]
    public async Task Get_ValidRequest_RendersLoginForm()
    {
        using var response = await client.GetAsync(AuthorizeUrl());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("no-store", response.Headers.GetValues("Cache-Control"));
        Assert.Contains("name=\"username\"", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Get_WithRussianAcceptLanguage_RendersRussianLoginForm()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, AuthorizeUrl());
        request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue("ru"));

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("lang=\"ru\"", html);
        Assert.Contains("Имя пользователя", html);
        Assert.Contains("Войти", html);
    }

    [Fact]
    public async Task Get_UnknownClient_ReturnsBadRequestWithoutRedirect()
    {
        using var response = await client.GetAsync(AuthorizeUrl(clientId: "unknown"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(response.Headers.Contains("Location"));
    }

    [Fact]
    public async Task Get_UnregisteredRedirectUri_ReturnsBadRequestWithoutRedirect()
    {
        using var response = await client.GetAsync(
            AuthorizeUrl(redirectUri: "http://127.0.0.1:5199/other"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(response.Headers.Contains("Location"));
    }

    [Fact]
    public async Task Get_UnsupportedResponseType_RedirectsWithErrorAndState()
    {
        using var response = await client.GetAsync(AuthorizeUrl(responseType: "token"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var query = ParseQuery(response.Headers.Location!);
        Assert.Equal("unsupported_response_type", query["error"]);
        Assert.Equal(State, query["state"]);
    }

    [Fact]
    public async Task Get_ClientWithoutAuthorizationCodeGrant_RedirectsWithUnauthorizedClient()
    {
        using var restricted = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IClientPrincipalFactory>();
                services.AddSingleton<IClientPrincipalFactory>(new ClientWithoutAuthorizationCode());
            });
        });
        using var restrictedClient = restricted.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        using var response = await restrictedClient.GetAsync(AuthorizeUrl());

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("unauthorized_client", ParseQuery(response.Headers.Location!)["error"]);
    }

    [Fact]
    public async Task Post_ValidCredentials_RedirectsWithCodeAndState()
    {
        using var response = await PostLoginAsync();

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var query = ParseQuery(response.Headers.Location!);
        Assert.False(string.IsNullOrWhiteSpace(query["code"]));
        Assert.Equal(State, query["state"]);
    }

    [Fact]
    public async Task Post_InvalidCredentials_RendersLoginFormWithError()
    {
        using var response = await PostLoginAsync(password: "wrong");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Location"));
        Assert.Contains("Invalid username or password.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Post_Cancel_RedirectsWithAccessDenied()
    {
        using var response = await PostLoginAsync(cancel: true);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("access_denied", ParseQuery(response.Headers.Location!)["error"]);
    }

    [Fact]
    public async Task FullFlow_ExchangesCodeForTokenAndCodeIsSingleUse()
    {
        using var authorizeResponse = await PostLoginAsync();
        var code = ParseQuery(authorizeResponse.Headers.Location!)["code"];
        Assert.False(string.IsNullOrWhiteSpace(code));

        using var tokenResponse = await PostTokenAsync(code!);
        Assert.Equal(HttpStatusCode.OK, tokenResponse.StatusCode);

        using var document = JsonDocument.Parse(await tokenResponse.Content.ReadAsStringAsync());
        var root = document.RootElement;
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("access_token").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("refresh_token").GetString()));

        using var reusedResponse = await PostTokenAsync(code!);
        Assert.Equal(HttpStatusCode.BadRequest, reusedResponse.StatusCode);
        Assert.Equal("invalid_grant", await ReadErrorAsync(reusedResponse));
    }

    [Fact]
    public async Task MissingUserAuthenticator_ReturnsNotImplemented()
    {
        using var unconfigured = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IUserAuthenticator>();
            });
        });
        using var unconfiguredClient = unconfigured.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });

        using var response = await unconfiguredClient.GetAsync(AuthorizeUrl());

        Assert.Equal(HttpStatusCode.NotImplemented, response.StatusCode);
    }

    [Fact]
    public async Task Get_MissingCodeChallenge_RedirectsWithInvalidRequest()
    {
        using var response = await client.GetAsync(AuthorizeUrl(codeChallenge: null, codeChallengeMethod: null));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var query = ParseQuery(response.Headers.Location!);
        Assert.Equal("invalid_request", query["error"]);
        Assert.Equal(State, query["state"]);
    }

    [Fact]
    public async Task Get_PlainCodeChallengeMethod_RedirectsWithInvalidRequest()
    {
        using var response = await client.GetAsync(
            AuthorizeUrl(codeChallengeMethod: "plain"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("invalid_request", ParseQuery(response.Headers.Location!)["error"]);
    }

    [Fact]
    public async Task Get_ValidRequest_IncludesIssuerInRedirectOnError()
    {
        using var response = await client.GetAsync(AuthorizeUrl(responseType: "token"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("http://127.0.0.1:5199", ParseQuery(response.Headers.Location!)["iss"]);
    }

    [Fact]
    public async Task Post_WrongCodeVerifier_ReturnsInvalidGrant()
    {
        using var authorizeResponse = await PostLoginAsync();
        var code = ParseQuery(authorizeResponse.Headers.Location!)["code"];

        using var tokenResponse = await PostTokenAsync(code!, codeVerifier: "wrong-verifier-wrong-verifier-wrong-verifier");

        Assert.Equal(HttpStatusCode.BadRequest, tokenResponse.StatusCode);
        Assert.Equal("invalid_grant", await ReadErrorAsync(tokenResponse));
    }

    [Fact]
    public async Task Post_MissingCodeVerifier_ReturnsInvalidGrant()
    {
        using var authorizeResponse = await PostLoginAsync();
        var code = ParseQuery(authorizeResponse.Headers.Location!)["code"];

        using var tokenResponse = await PostTokenAsync(code!, codeVerifier: null);

        Assert.Equal(HttpStatusCode.BadRequest, tokenResponse.StatusCode);
        Assert.Equal("invalid_grant", await ReadErrorAsync(tokenResponse));
    }

    private static string AuthorizeUrl(
        string clientId = ClientId,
        string redirectUri = RedirectUri,
        string responseType = "code",
        string? codeChallenge = PkceTestData.Challenge,
        string? codeChallengeMethod = PkceTestData.Method)
    {
        var values = new Dictionary<string, string?>
        {
            ["response_type"] = responseType,
            ["client_id"] = clientId,
            ["redirect_uri"] = redirectUri,
            ["state"] = State,
            ["code_challenge"] = codeChallenge,
            ["code_challenge_method"] = codeChallengeMethod,
        };

        return QueryHelpers.AddQueryString("/oauth/authorize", values);
    }

    private Task<HttpResponseMessage> PostLoginAsync(
        string password = "password",
        bool cancel = false)
    {
        var values = new Dictionary<string, string>
        {
            ["response_type"] = "code",
            ["client_id"] = ClientId,
            ["redirect_uri"] = RedirectUri,
            ["state"] = State,
            ["code_challenge"] = PkceTestData.Challenge,
            ["code_challenge_method"] = PkceTestData.Method,
            ["username"] = "alice",
            ["password"] = password,
        };

        if (cancel)
        {
            values["cancel"] = "1";
        }

        return client.PostAsync("/oauth/authorize", new FormUrlEncodedContent(values));
    }

    private Task<HttpResponseMessage> PostTokenAsync(string code, string? codeVerifier = PkceTestData.Verifier)
    {
        var values = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = RedirectUri,
        };

        if (codeVerifier is not null)
        {
            values["code_verifier"] = codeVerifier;
        }

        var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = new FormUrlEncodedContent(values),
        };

        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes("client:secret")));

        return client.SendAsync(request);
    }

    private static Dictionary<string, string?> ParseQuery(Uri location)
    {
        return QueryHelpers.ParseQuery(location.Query)
            .ToDictionary(
                pair => pair.Key,
                pair => (string?)pair.Value.ToString(),
                StringComparer.Ordinal);
    }

    private static async Task<string?> ReadErrorAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("error").GetString();
    }

    private sealed class ClientWithoutAuthorizationCode : IClientPrincipalFactory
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

        private static ClientPrincipal Create(string clientId)
        {
            return new ClientPrincipal(
                new ClientIdentity(clientId),
                new HashSet<string>(StringComparer.Ordinal) { "client_credentials" },
                new HashSet<Uri> { new(RedirectUri) });
        }
    }
}
