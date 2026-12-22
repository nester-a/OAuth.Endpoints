using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace OAuth.Endpoints.Tests.Integration;

public sealed class ResourceIndicatorTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string ClientId = "client";
    private const string ClientSecret = "secret";
    private const string RedirectUri = "http://127.0.0.1:5199/callback";
    private const string Resource = "https://api.example.com/";

    private readonly HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
    });

    [Fact]
    public async Task ClientCredentials_WithResource_IssuesTokenForResource()
    {
        using var response = await PostTokenAsync(
            ("grant_type", "client_credentials"),
            ("resource", Resource));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var accessToken = await ReadAccessTokenAsync(response);

        using var introspection = await IntrospectAsync(accessToken);
        var audience = introspection.RootElement.GetProperty("aud").EnumerateArray()
            .Select(value => value.GetString())
            .ToArray();
        Assert.Equal(new[] { Resource }, audience);
    }

    [Fact]
    public async Task ClientCredentials_WithoutResource_UsesDefaultAudience()
    {
        using var response = await PostTokenAsync(("grant_type", "client_credentials"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var accessToken = await ReadAccessTokenAsync(response);

        using var introspection = await IntrospectAsync(accessToken);
        var audience = introspection.RootElement.GetProperty("aud").EnumerateArray()
            .Select(value => value.GetString())
            .ToArray();
        Assert.Equal(new[] { "oauth-endpoints-sample" }, audience);
    }

    [Fact]
    public async Task ClientCredentials_WithRelativeResource_ReturnsInvalidTarget()
    {
        using var response = await PostTokenAsync(
            ("grant_type", "client_credentials"),
            ("resource", "/relative"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_target", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task ClientCredentials_WithFragment_ReturnsInvalidTarget()
    {
        using var response = await PostTokenAsync(
            ("grant_type", "client_credentials"),
            ("resource", "https://api.example.com/#fragment"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_target", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task ClientCredentials_WithDuplicateResources_IssuesSingleAudience()
    {
        using var response = await PostTokenAsync(
            ("grant_type", "client_credentials"),
            ("resource", Resource),
            ("resource", Resource));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var accessToken = await ReadAccessTokenAsync(response);

        using var introspection = await IntrospectAsync(accessToken);
        Assert.Single(introspection.RootElement.GetProperty("aud").EnumerateArray());
    }

    [Fact]
    public async Task PasswordGrant_WithResource_IssuesTokenForResource()
    {
        using var response = await PostTokenAsync(
            ("grant_type", "password"),
            ("username", "alice"),
            ("password", "password"),
            ("resource", Resource));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var accessToken = await ReadAccessTokenAsync(response);

        using var introspection = await IntrospectAsync(accessToken);
        var audience = introspection.RootElement.GetProperty("aud").EnumerateArray()
            .Select(value => value.GetString())
            .ToArray();
        Assert.Equal(new[] { Resource }, audience);
    }

    [Fact]
    public async Task RefreshTokenGrant_WithResource_ReturnsInvalidTarget()
    {
        var refreshToken = await GetRefreshTokenAsync();

        using var response = await PostTokenAsync(
            ("grant_type", "refresh_token"),
            ("refresh_token", refreshToken!),
            ("resource", Resource));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_target", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task RequireResource_WithoutResource_ReturnsInvalidTarget()
    {
        using var required = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
                services.Configure<ResourceIndicatorOptions>(options => options.RequireResource = true));
        });
        using var requiredClient = required.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = Form(("grant_type", "client_credentials")),
        };
        request.Headers.Authorization = Basic();

        using var response = await requiredClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_target", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task WithoutResourceIndicatorProcessor_ResourceIsIgnored()
    {
        using var disabled = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.FirstOrDefault(
                    service => service.ServiceType.FullName == "OAuth.Endpoints.ResourceIndicatorProcessor");

                if (descriptor is not null)
                {
                    services.Remove(descriptor);
                }
            });
        });
        using var disabledClient = disabled.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = Form(
                ("grant_type", "client_credentials"),
                ("resource", "/relative")),
        };
        request.Headers.Authorization = Basic();

        using var response = await disabledClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AllowMultipleDisabled_WithTwoResources_ReturnsInvalidTarget()
    {
        using var single = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
                services.Configure<ResourceIndicatorOptions>(options => options.AllowMultiple = false));
        });
        using var singleClient = single.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = Form(
                ("grant_type", "client_credentials"),
                ("resource", Resource),
                ("resource", "https://other.example.com/")),
        };
        request.Headers.Authorization = Basic();

        using var response = await singleClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_target", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task EmptyResource_IsIgnored()
    {
        using var response = await PostTokenAsync(
            ("grant_type", "client_credentials"),
            ("resource", string.Empty));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var accessToken = await ReadAccessTokenAsync(response);

        using var introspection = await IntrospectAsync(accessToken);
        var audience = introspection.RootElement.GetProperty("aud").EnumerateArray()
            .Select(value => value.GetString())
            .ToArray();
        Assert.Equal(new[] { "oauth-endpoints-sample" }, audience);
    }

    [Fact]
    public async Task WhitespaceResource_IsIgnored()
    {
        using var response = await PostTokenAsync(
            ("grant_type", "password"),
            ("username", "alice"),
            ("password", "password"),
            ("resource", "   "));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task EmptyResource_WithRequireResource_ReturnsInvalidTarget()
    {
        using var required = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
                services.Configure<ResourceIndicatorOptions>(options => options.RequireResource = true));
        });
        using var requiredClient = required.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = Form(
                ("grant_type", "client_credentials"),
                ("resource", string.Empty)),
        };
        request.Headers.Authorization = Basic();

        using var response = await requiredClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_target", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task MixedEmptyAndValidResource_OnlyValidIsProcessed()
    {
        using var response = await PostTokenAsync(
            ("grant_type", "client_credentials"),
            ("resource", string.Empty),
            ("resource", Resource));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var accessToken = await ReadAccessTokenAsync(response);

        using var introspection = await IntrospectAsync(accessToken);
        var audience = introspection.RootElement.GetProperty("aud").EnumerateArray()
            .Select(value => value.GetString())
            .ToArray();
        Assert.Equal(new[] { Resource }, audience);
    }

    [Fact]
    public async Task RequireResourceGrantType_WithoutResource_ReturnsInvalidTarget()
    {
        using var required = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
                services.Configure<ResourceIndicatorOptions>(options =>
                    options.RequireResourceGrantTypes.Add("client_credentials")));
        });
        using var requiredClient = required.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = Form(("grant_type", "client_credentials")),
        };
        request.Headers.Authorization = Basic();

        using var response = await requiredClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_target", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task RequireResourceGrantType_OtherGrantWithoutResource_Succeeds()
    {
        using var required = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
                services.Configure<ResourceIndicatorOptions>(options =>
                    options.RequireResourceGrantTypes.Add("client_credentials")));
        });
        using var requiredClient = required.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = Form(
                ("grant_type", "password"),
                ("username", "alice"),
                ("password", "password")),
        };
        request.Headers.Authorization = Basic();

        using var response = await requiredClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task RejectResourceGrantType_WithResource_ReturnsInvalidRequest()
    {
        using var rejecting = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
                services.Configure<ResourceIndicatorOptions>(options =>
                    options.RejectResourceGrantTypes.Add("password")));
        });
        using var rejectingClient = rejecting.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = Form(
                ("grant_type", "password"),
                ("username", "alice"),
                ("password", "password"),
                ("resource", Resource)),
        };
        request.Headers.Authorization = Basic();

        using var response = await rejectingClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_request", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task RejectResourceGrantType_WithEmptyResource_Succeeds()
    {
        using var rejecting = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
                services.Configure<ResourceIndicatorOptions>(options =>
                    options.RejectResourceGrantTypes.Add("password")));
        });
        using var rejectingClient = rejecting.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = Form(
                ("grant_type", "password"),
                ("username", "alice"),
                ("password", "password"),
                ("resource", string.Empty)),
        };
        request.Headers.Authorization = Basic();

        using var response = await rejectingClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task RejectResourceGrantType_TakesPrecedenceOverRequire()
    {
        using var rejecting = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
                services.Configure<ResourceIndicatorOptions>(options =>
                {
                    options.RequireResourceGrantTypes.Add("password");
                    options.RejectResourceGrantTypes.Add("password");
                }));
        });
        using var rejectingClient = rejecting.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = Form(
                ("grant_type", "password"),
                ("username", "alice"),
                ("password", "password"),
                ("resource", Resource)),
        };
        request.Headers.Authorization = Basic();

        using var response = await rejectingClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_request", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task ResourceIndicatorValidator_RejectsResource_ReturnsInvalidTarget()
    {
        using var rejecting = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IResourceIndicatorValidator>();
                services.AddSingleton<IResourceIndicatorValidator, RejectingValidator>();
            });
        });
        using var rejectingClient = rejecting.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = Form(
                ("grant_type", "client_credentials"),
                ("resource", Resource)),
        };
        request.Headers.Authorization = Basic();

        using var response = await rejectingClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_target", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task InvalidTarget_ErrorDescription_IsLocalized()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = Form(
                ("grant_type", "client_credentials"),
                ("resource", "/relative")),
        };
        request.Headers.Authorization = Basic();
        request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue("ru"));

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("invalid_target", document.RootElement.GetProperty("error").GetString());
        Assert.Contains(
            "Запрошенный ресурс",
            document.RootElement.GetProperty("error_description").GetString());
    }

    [Fact]
    public async Task AuthorizationRequest_WithResource_RendersHiddenResourceField()
    {
        var url = QueryHelpers.AddQueryString("/oauth/authorize", new Dictionary<string, string?>
        {
            ["response_type"] = "code",
            ["client_id"] = ClientId,
            ["redirect_uri"] = RedirectUri,
            ["resource"] = Resource,
            ["code_challenge"] = PkceTestData.Challenge,
            ["code_challenge_method"] = PkceTestData.Method,
        });

        using var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains($"name=\"resource\" value=\"{Resource}\"", html);
        Assert.Contains($"name=\"code_challenge\" value=\"{PkceTestData.Challenge}\"", html);
    }

    [Fact]
    public async Task AuthorizationRequest_WithRelativeResource_RedirectsWithInvalidTarget()
    {
        var url = QueryHelpers.AddQueryString("/oauth/authorize", new Dictionary<string, string?>
        {
            ["response_type"] = "code",
            ["client_id"] = ClientId,
            ["redirect_uri"] = RedirectUri,
            ["state"] = "state-1",
            ["resource"] = "/relative",
            ["code_challenge"] = PkceTestData.Challenge,
            ["code_challenge_method"] = PkceTestData.Method,
        });

        using var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var query = QueryHelpers.ParseQuery(response.Headers.Location!.Query);
        Assert.Equal("invalid_target", query["error"]);
        Assert.Equal("state-1", query["state"]);
    }

    [Fact]
    public async Task AuthorizationCodeFlow_WithResource_IssuesTokenForGrantedResource()
    {
        var code = await PostLoginAsync(Resource);

        using var response = await PostTokenAsync(
            ("grant_type", "authorization_code"),
            ("code", code),
            ("redirect_uri", RedirectUri),
            ("code_verifier", PkceTestData.Verifier),
            ("resource", Resource));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var accessToken = await ReadAccessTokenAsync(response);

        using var introspection = await IntrospectAsync(accessToken);
        var audience = introspection.RootElement.GetProperty("aud").EnumerateArray()
            .Select(value => value.GetString())
            .ToArray();
        Assert.Equal(new[] { Resource }, audience);
    }

    [Fact]
    public async Task AuthorizationCodeFlow_WithOmittedResource_UsesGrantedResource()
    {
        var code = await PostLoginAsync(Resource);

        using var response = await PostTokenAsync(
            ("grant_type", "authorization_code"),
            ("code", code),
            ("redirect_uri", RedirectUri),
            ("code_verifier", PkceTestData.Verifier));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var accessToken = await ReadAccessTokenAsync(response);

        using var introspection = await IntrospectAsync(accessToken);
        var audience = introspection.RootElement.GetProperty("aud").EnumerateArray()
            .Select(value => value.GetString())
            .ToArray();
        Assert.Equal(new[] { Resource }, audience);
    }

    [Fact]
    public async Task AuthorizationCodeFlow_WithResourceNotGranted_ReturnsInvalidTarget()
    {
        var code = await PostLoginAsync(Resource);

        using var response = await PostTokenAsync(
            ("grant_type", "authorization_code"),
            ("code", code),
            ("redirect_uri", RedirectUri),
            ("code_verifier", PkceTestData.Verifier),
            ("resource", "https://other.example.com/"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_target", await ReadErrorAsync(response));
    }

    private async Task<string> PostLoginAsync(string resource)
    {
        using var response = await client.PostAsync(
            "/oauth/authorize",
            Form(
                ("response_type", "code"),
                ("client_id", ClientId),
                ("redirect_uri", RedirectUri),
                ("state", "state-1"),
                ("resource", resource),
                ("code_challenge", PkceTestData.Challenge),
                ("code_challenge_method", PkceTestData.Method),
                ("username", "alice"),
                ("password", "password")));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return QueryHelpers.ParseQuery(response.Headers.Location!.Query)["code"].ToString();
    }

    private async Task<HttpResponseMessage> PostTokenAsync(params (string Key, string Value)[] values)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/token")
        {
            Content = Form(values),
        };
        request.Headers.Authorization = Basic();

        return await client.SendAsync(request);
    }

    private async Task<string?> GetRefreshTokenAsync()
    {
        using var response = await PostTokenAsync(
            ("grant_type", "password"),
            ("username", "alice"),
            ("password", "password"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("refresh_token").GetString();
    }

    private async Task<JsonDocument> IntrospectAsync(string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/oauth/introspect")
        {
            Content = Form(("token", token)),
        };
        request.Headers.Authorization = Basic();

        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private static async Task<string> ReadAccessTokenAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("access_token").GetString()!;
    }

    private static async Task<string?> ReadErrorAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("error").GetString();
    }

    private static FormUrlEncodedContent Form(params (string Key, string Value)[] values)
    {
        return new FormUrlEncodedContent(
            values.Select(value => new KeyValuePair<string, string>(value.Key, value.Value)));
    }

    private static AuthenticationHeaderValue Basic()
    {
        return new AuthenticationHeaderValue(
            "Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"{ClientId}:{ClientSecret}")));
    }

    private sealed class RejectingValidator : IResourceIndicatorValidator
    {
        public ValueTask<ResourceIndicatorValidationResult> ValidateAsync(
            ResourceIndicatorValidationContext context,
            CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(
                ResourceIndicatorValidationResult.Invalid("Rejected by the test validator."));
        }
    }
}
