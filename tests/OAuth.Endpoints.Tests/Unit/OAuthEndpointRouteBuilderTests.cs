using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class OAuthEndpointRouteBuilderTests
{
    [Fact]
    public void MapIntrospect_WithoutService_Throws()
    {
        using var app = CreateApp();
        var routes = app.MapOAuthEndpoints();

        var exception = Assert.Throws<InvalidOperationException>(() => routes.MapIntrospect());

        Assert.Contains(nameof(ITokenIntrospectionService), exception.Message);
    }

    [Fact]
    public void MapRevoke_WithoutService_Throws()
    {
        using var app = CreateApp();
        var routes = app.MapOAuthEndpoints();

        var exception = Assert.Throws<InvalidOperationException>(() => routes.MapRevoke());

        Assert.Contains(nameof(ITokenRevocationService), exception.Message);
    }

    [Fact]
    public void MapIntrospect_WithService_MapsEndpoint()
    {
        using var app = CreateApp(
            services => services.AddSingleton<ITokenIntrospectionService, FakeIntrospectionService>());
        var routes = app.MapOAuthEndpoints();

        Assert.Same(routes, routes.MapIntrospect());
        Assert.Contains(GetRoutes(routes), route => route.RoutePattern.RawText == "/oauth/introspect");
    }

    [Fact]
    public void MapRevoke_WithService_MapsEndpoint()
    {
        using var app = CreateApp(
            services => services.AddSingleton<ITokenRevocationService, FakeRevocationService>());
        var routes = app.MapOAuthEndpoints();

        Assert.Same(routes, routes.MapRevoke());
        Assert.Contains(GetRoutes(routes), route => route.RoutePattern.RawText == "/oauth/revoke");
    }

    [Fact]
    public void MapIntrospect_WithScopedService_MapsEndpoint()
    {
        using var app = CreateApp(
            services => services.AddScoped<ITokenIntrospectionService, FakeIntrospectionService>());
        var routes = app.MapOAuthEndpoints();

        Assert.Same(routes, routes.MapIntrospect());
    }

    private static WebApplication CreateApp(Action<IServiceCollection>? configure = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddOAuthEndpointsSupport();
        configure?.Invoke(builder.Services);
        return builder.Build();
    }

    private static IEnumerable<RouteEndpoint> GetRoutes(IEndpointRouteBuilder routes)
    {
        return routes.DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>();
    }

    private sealed class FakeIntrospectionService : ITokenIntrospectionService
    {
        public Task<TokenIntrospectionResult?> IntrospectAsync(
            string token,
            string? tokenTypeHint,
            string clientId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<TokenIntrospectionResult?>(null);
        }
    }

    private sealed class FakeRevocationService : ITokenRevocationService
    {
        public Task<bool> RevokeAsync(
            string token,
            string? tokenTypeHint,
            string clientId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(true);
        }
    }
}
