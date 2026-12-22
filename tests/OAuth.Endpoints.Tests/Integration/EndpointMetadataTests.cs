using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using OAuth.Endpoints.Authentication;
using OAuth.Endpoints.Authorization;

namespace OAuth.Endpoints.Tests.Integration;

public sealed class EndpointMetadataTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public void OAuthEndpoints_ExposeTagsAndNames()
    {
        var endpoints = GetOAuthEndpoints(factory);

        Assert.Equal(5, endpoints.Count);

        foreach (var endpoint in endpoints)
        {
            var tags = endpoint.Metadata.GetMetadata<ITagsMetadata>();
            Assert.NotNull(tags);
            Assert.Contains(OAuthEndpointMetadata.Tag, tags.Tags);

            Assert.NotNull(endpoint.Metadata.GetMetadata<EndpointNameMetadata>());
        }

        AssertNames(endpoints, "/oauth/token", "POST", OAuthEndpointMetadata.Token);
        AssertNames(endpoints, "/oauth/authorize", "GET", OAuthEndpointMetadata.AuthorizeGet);
        AssertNames(endpoints, "/oauth/authorize", "POST", OAuthEndpointMetadata.AuthorizePost);
        AssertNames(endpoints, "/oauth/introspect", "POST", OAuthEndpointMetadata.Introspect);
        AssertNames(endpoints, "/oauth/revoke", "POST", OAuthEndpointMetadata.Revoke);
    }

    [Theory]
    [InlineData("/oauth/token", "POST", AllowGrantTypeRequirement.PolicyName)]
    [InlineData("/oauth/introspect", "POST", RequireClientRequirement.PolicyName)]
    [InlineData("/oauth/revoke", "POST", RequireClientRequirement.PolicyName)]
    public void ProtectedEndpoints_DeclareOAuthBasicScheme(string path, string method, string policy)
    {
        var route = GetOAuthEndpoints(factory).Single(e => e.RoutePattern.RawText == path && UsesMethod(e, method));
        var authorizeData = route.Metadata.GetOrderedMetadata<IAuthorizeData>().Single();

        Assert.Equal(policy, authorizeData.Policy);
        Assert.Equal(OAuthBasicAuthentication.SchemeName, authorizeData.AuthenticationSchemes);
    }

    [Fact]
    public void AuthorizeEndpoint_IsAnonymous()
    {
        var authorize = GetOAuthEndpoints(factory).Where(e => e.RoutePattern.RawText == "/oauth/authorize");

        Assert.Equal(2, authorize.Count());
        Assert.All(authorize, endpoint =>
            Assert.Empty(endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>()));
    }

    private static List<RouteEndpoint> GetOAuthEndpoints(WebApplicationFactory<Program> app)
    {
        var dataSources = app.Services.GetRequiredService<IEnumerable<EndpointDataSource>>();
        return dataSources.SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText is "/oauth/token"
                or "/oauth/authorize"
                or "/oauth/introspect"
                or "/oauth/revoke")
            .ToList();
    }

    private static bool UsesMethod(RouteEndpoint endpoint, string method)
    {
        var methods = endpoint.Metadata.GetMetadata<HttpMethodMetadata>();
        return methods?.HttpMethods.Contains(method) == true;
    }

    private static void AssertNames(
        IEnumerable<RouteEndpoint> endpoints,
        string path,
        string method,
        string expectedName)
    {
        var endpoint = endpoints.Single(e => e.RoutePattern.RawText == path && UsesMethod(e, method));
        Assert.Equal(expectedName, endpoint.Metadata.GetMetadata<EndpointNameMetadata>()?.EndpointName);
    }
}
