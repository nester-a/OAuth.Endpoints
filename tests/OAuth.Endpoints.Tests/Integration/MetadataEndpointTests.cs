using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace OAuth.Endpoints.Tests.Integration;

public sealed class MetadataEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task Get_ReturnsAuthorizationServerMetadata()
    {
        using var response = await client.GetAsync("/.well-known/oauth-authorization-server");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("public", response.Headers.CacheControl!.ToString());

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;

        Assert.Equal("http://127.0.0.1:5199", root.GetProperty("issuer").GetString());
        Assert.Equal(
            "http://127.0.0.1:5199/oauth/authorize",
            root.GetProperty("authorization_endpoint").GetString());
        Assert.Equal(
            "http://127.0.0.1:5199/oauth/token",
            root.GetProperty("token_endpoint").GetString());
        Assert.Equal(
            "http://127.0.0.1:5199/oauth/introspect",
            root.GetProperty("introspection_endpoint").GetString());
        Assert.Equal(
            "http://127.0.0.1:5199/oauth/revoke",
            root.GetProperty("revocation_endpoint").GetString());

        Assert.Equal(
            new[] { "code" },
            root.GetProperty("response_types_supported").EnumerateArray()
                .Select(value => value.GetString()).ToArray());
        Assert.Equal(
            new[] { "client_credentials", "password", "refresh_token", "authorization_code" },
            root.GetProperty("grant_types_supported").EnumerateArray()
                .Select(value => value.GetString()).ToArray());
        Assert.Equal(
            new[] { "client_secret_basic" },
            root.GetProperty("token_endpoint_auth_methods_supported").EnumerateArray()
                .Select(value => value.GetString()).ToArray());
        Assert.Equal(
            new[] { "S256" },
            root.GetProperty("code_challenge_methods_supported").EnumerateArray()
                .Select(value => value.GetString()).ToArray());
        Assert.True(root.GetProperty("authorization_response_iss_parameter_supported").GetBoolean());
    }

    [Fact]
    public async Task Get_UnknownSuffix_ReturnsNotFound()
    {
        using var response = await client.GetAsync("/.well-known/oauth-authorization-server/extra");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Get_WithIssuerPath_ServesSuffixDocument()
    {
        using var tenant = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
                services.Configure<OAuthServerOptions>(
                    options => options.Issuer = "https://auth.example.com/tenant"));
        });
        using var tenantClient = tenant.CreateClient();

        using var documentResponse = await tenantClient.GetAsync(
            "/.well-known/oauth-authorization-server/tenant");
        Assert.Equal(HttpStatusCode.OK, documentResponse.StatusCode);

        using var document = JsonDocument.Parse(await documentResponse.Content.ReadAsStringAsync());
        Assert.Equal("https://auth.example.com/tenant", document.RootElement.GetProperty("issuer").GetString());
        Assert.Equal(
            "https://auth.example.com/tenant/oauth/token",
            document.RootElement.GetProperty("token_endpoint").GetString());

        using var otherResponse = await tenantClient.GetAsync(
            "/.well-known/oauth-authorization-server/other");
        Assert.Equal(HttpStatusCode.NotFound, otherResponse.StatusCode);
    }
}
