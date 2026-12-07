using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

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

    [Fact]
    public void WithPkce_RegistersProcessor()
    {
        var services = new ServiceCollection();
        var oauth = services.AddOAuthEndpointsSupport();

        var result = oauth.WithPkce();

        Assert.Same(oauth, result);
        Assert.Contains(services, service => service.ServiceType.FullName == "OAuth.Endpoints.PkceProcessor");
    }

    [Fact]
    public void WithPkce_CalledTwice_DoesNotDuplicateRegistrations()
    {
        var services = new ServiceCollection();

        services.AddOAuthEndpointsSupport()
            .WithPkce()
            .WithPkce();

        Assert.Single(services, service => service.ServiceType.FullName == "OAuth.Endpoints.PkceProcessor");
    }

    [Fact]
    public void WithIssuer_NormalizesTrailingSlash()
    {
        var services = new ServiceCollection();
        services.AddOAuthEndpointsSupport().WithIssuer("https://auth.example.com/");

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<OAuthServerOptions>>().Value;

        Assert.Equal("https://auth.example.com", options.Issuer);
    }

    [Fact]
    public void WithIssuer_AllowsLoopbackHttp()
    {
        var services = new ServiceCollection();

        services.AddOAuthEndpointsSupport().WithIssuer("http://127.0.0.1:5199");
    }

    [Theory]
    [InlineData("http://auth.example.com")]
    [InlineData("https://auth.example.com/?a=1")]
    [InlineData("https://auth.example.com/#fragment")]
    [InlineData("/relative")]
    public void WithIssuer_InvalidIssuer_Throws(string issuer)
    {
        var services = new ServiceCollection();
        var oauth = services.AddOAuthEndpointsSupport();

        Assert.ThrowsAny<ArgumentException>(() => oauth.WithIssuer(issuer));
    }

    private sealed class RunnableService;
}
