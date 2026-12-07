using Microsoft.Extensions.DependencyInjection;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class OAuthEndpointsServicesBuilderTests
{
    [Fact]
    public void AddOAuthEndpointsSupport_ReturnsBuilderWithUnderlyingCollection()
    {
        var services = new ServiceCollection();

        var result = services.AddOAuthEndpointsSupport();

        Assert.IsType<OAuthEndpointsServicesBuilder>(result);
        Assert.Same(services, result.Services);
        Assert.False(typeof(IServiceCollection).IsAssignableFrom(result.GetType()));
    }

    [Fact]
    public void Services_RegistrationsAreAddedToTheUnderlyingCollection()
    {
        var services = new ServiceCollection();
        var oauth = services.AddOAuthEndpointsSupport();

        oauth.Services.AddSingleton<RunnableService>();

        Assert.Contains(services, service => service.ServiceType == typeof(RunnableService));
    }

    [Fact]
    public void WithResourceIndicators_ReturnsSameInstanceAndRegistersValidator()
    {
        var services = new ServiceCollection();
        var oauth = services.AddOAuthEndpointsSupport();

        var result = oauth.WithResourceIndicators();

        Assert.Same(oauth, result);
        Assert.Contains(services, service => service.ServiceType == typeof(IResourceIndicatorValidator));
    }

    [Fact]
    public void WithResourceIndicators_CalledTwice_DoesNotDuplicateRegistrations()
    {
        var services = new ServiceCollection();

        services.AddOAuthEndpointsSupport()
            .WithResourceIndicators()
            .WithResourceIndicators();

        Assert.Single(services, service => service.ServiceType == typeof(IResourceIndicatorValidator));
    }

    private sealed class RunnableService;
}
