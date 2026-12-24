using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using OAuth.Endpoints.Authentication;
using OAuth.Endpoints.OpenApi;
using Swashbuckle.AspNetCore.Swagger;

// Microsoft.OpenApi exposes incomplete nullability annotations for collections such as
// OpenApiDocument.Paths / OpenApiPathItem.Operations, which produces CS8602 noise in tests.
#nullable disable

namespace OAuth.Endpoints.OpenApi.Tests;

public sealed class SwaggerDocumentTests
{
    [Fact]
    public void Document_DescribesOAuthEndpoints()
    {
        using var factory = CreateFactory();
        var document = GetDocument(factory);

        Assert.NotNull(document);

        var token = document.Paths["/oauth/token"]!.Operations[HttpMethod.Post]!;
        Assert.Equal(OAuthEndpointMetadata.Token, token.OperationId);
        var form = token.RequestBody!.Content["application/x-www-form-urlencoded"].Schema!;
        Assert.Contains("grant_type", form.Properties!.Keys);
        Assert.Contains("grant_type", form.Required!);
        Assert.NotNull(token.Responses["200"]);
        Assert.NotNull(token.Responses["400"]);
        Assert.NotNull(token.Responses["401"]);

        var unauthorized = (OpenApiResponse)token.Responses["401"];
        Assert.Contains("WWW-Authenticate", unauthorized.Headers!.Keys);

        var requirement = Assert.Single(token.Security!);
        Assert.Contains(
            requirement.Keys,
            scheme => string.Equals(scheme.Reference?.Id, OAuthBasicAuthentication.SchemeName, StringComparison.Ordinal));

        var authorize = document.Paths["/oauth/authorize"]!.Operations[HttpMethod.Get]!;
        Assert.Equal(OAuthEndpointMetadata.AuthorizeGet, authorize.OperationId);
        Assert.Contains(authorize.Parameters!, parameter => parameter.Name == "client_id");
        Assert.Empty(authorize.Security ?? []);

        var authorizePost = document.Paths["/oauth/authorize"]!.Operations[HttpMethod.Post]!;
        Assert.NotNull(authorizePost.RequestBody);

        var introspect = document.Paths["/oauth/introspect"]!.Operations[HttpMethod.Post]!;
        Assert.Equal(OAuthEndpointMetadata.Introspect, introspect.OperationId);
        var introspectionSchema = introspect.Responses["200"].Content!["application/json"].Schema!;
        Assert.Contains("active", introspectionSchema.Properties!.Keys);

        var revoke = document.Paths["/oauth/revoke"]!.Operations[HttpMethod.Post]!;
        Assert.Equal(OAuthEndpointMetadata.Revoke, revoke.OperationId);
        Assert.Null(revoke.Responses["200"].Content);

        var metadata = document.Paths["/.well-known/oauth-authorization-server"]!.Operations[HttpMethod.Get]!;
        Assert.Equal(OAuthEndpointMetadata.Metadata, metadata.OperationId);
    }

    [Fact]
    public void Document_RegistersOAuthBasicSchemeAndOAuthTag()
    {
        using var factory = CreateFactory();
        var document = GetDocument(factory);

        var scheme = document.Components.SecuritySchemes[OAuthBasicAuthentication.SchemeName];
        Assert.Equal(SecuritySchemeType.Http, scheme.Type);
        Assert.Equal("basic", scheme.Scheme);

        Assert.Contains(document.Tags!, tag => string.Equals(tag.Name, OAuthEndpointMetadata.Tag, StringComparison.Ordinal));
        Assert.All(
            document.Tags!,
            tag => Assert.Contains(
                document.Paths!.Values
                    .SelectMany(path => path.Operations.Values)
                    .SelectMany(operation => operation.Tags!),
                usedTag => string.Equals(usedTag.Name, tag.Name, StringComparison.Ordinal)));
    }

    [Fact]
    public void Document_DescriptionsAreLocalized()
    {
        using var factory = CreateFactory();
        var provider = factory.Services.GetRequiredService<ISwaggerProvider>();
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("en");
            var english = provider.GetSwagger("v1");
            Assert.Equal("Token endpoint (RFC 6749, Section 3.2).",
                english.Paths["/oauth/token"]!.Operations[HttpMethod.Post]!.Summary);

            CultureInfo.CurrentUICulture = new CultureInfo("ru");
            var russian = provider.GetSwagger("v1");
            var token = russian.Paths["/oauth/token"]!.Operations[HttpMethod.Post]!;
            Assert.Equal("Конечная точка выдачи токена (RFC 6749, раздел 3.2).", token.Summary);
            Assert.Equal("Запрос токена в формате application/x-www-form-urlencoded.", token.RequestBody!.Description);
            Assert.Equal("Запрошенный токен выдан.", token.Responses["200"].Description);
            var tokenSchema = token.Responses["200"].Content!["application/json"].Schema!;
            Assert.Equal("Access token, выданный сервером авторизации.",
                tokenSchema.Properties!["access_token"].Description);
            Assert.Equal("Конечные точки сервера авторизации OAuth 2.0.",
                Assert.Single(russian.Tags!, tag => tag.Name == OAuthEndpointMetadata.Tag).Description);
            Assert.Equal(
                "Аутентификация клиента OAuth 2.0 с помощью HTTP Basic (RFC 6749, раздел 2.3.1). " +
                "client_id и client_secret кодируются как application/x-www-form-urlencoded и передаются " +
                "в заголовке Authorization.",
                russian.Components.SecuritySchemes[OAuthBasicAuthentication.SchemeName].Description);

            CultureInfo.CurrentUICulture = new CultureInfo("en");
            var englishAgain = provider.GetSwagger("v1");
            var englishToken = englishAgain.Paths["/oauth/token"]!.Operations[HttpMethod.Post]!;
            Assert.Equal("Token endpoint (RFC 6749, Section 3.2).", englishToken.Summary);
            Assert.Equal("The access token issued by the authorization server.",
                englishToken.Responses["200"].Content!["application/json"].Schema!.Properties!["access_token"].Description);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    [Fact]
    public async Task SwaggerJson_IsLocalizedFromAcceptLanguage()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/swagger/v1/swagger.json");
        request.Headers.Add("Accept-Language", "ru");
        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();

        using var stream = await response.Content.ReadAsStreamAsync();
        using var document = JsonDocument.Parse(stream);
        var root = document.RootElement;

        Assert.Equal(
            "Конечная точка выдачи токена (RFC 6749, раздел 3.2).",
            root.GetProperty("paths").GetProperty("/oauth/token").GetProperty("post").GetProperty("summary").GetString());
        Assert.Equal(
            "Конечные точки сервера авторизации OAuth 2.0.",
            root.GetProperty("tags").EnumerateArray()
                .Single(tag => tag.GetProperty("name").GetString() == OAuthEndpointMetadata.Tag)
                .GetProperty("description").GetString());
    }

    private static WebApplicationFactory<Program> CreateFactory()
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddEndpointsApiExplorer();
                services.AddSwaggerGen(options => options.AddOAuthEndpoints());
            });
        });
    }

    private static OpenApiDocument GetDocument(WebApplicationFactory<Program> factory)
    {
        var provider = factory.Services.GetRequiredService<ISwaggerProvider>();
        return provider.GetSwagger("v1");
    }
}
