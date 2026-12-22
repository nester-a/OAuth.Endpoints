using System.Net.Http;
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
