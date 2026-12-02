using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OAuth.Endpoints.Authentication;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class OAuthBasicOptionsTests
{
    [Fact]
    public void NullTtl_IsValid()
    {
        Assert.NotNull(Resolve(ttl: null));
    }

    [Fact]
    public void PositiveTtl_IsValid()
    {
        Assert.NotNull(Resolve(TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public void ZeroTtl_IsRejected()
    {
        Assert.Throws<OptionsValidationException>(() => Resolve(TimeSpan.Zero));
    }

    [Fact]
    public void NegativeTtl_IsRejected()
    {
        Assert.Throws<OptionsValidationException>(() => Resolve(TimeSpan.FromSeconds(-1)));
    }

    private static OAuthBasicSchemeOptions Resolve(TimeSpan? ttl)
    {
        var services = new ServiceCollection();
        services.AddOAuthEndpointsSupport();

        if (ttl is not null)
        {
            services.Configure<OAuthBasicSchemeOptions>(OAuthBasicAuthentication.SchemeName, options =>
                options.PrincipalAbsoluteExpirationRelativeToNow = ttl);
        }

        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOptionsMonitor<OAuthBasicSchemeOptions>>()
            .Get(OAuthBasicAuthentication.SchemeName);
    }
}
