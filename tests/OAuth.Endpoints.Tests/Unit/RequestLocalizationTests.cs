using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OAuth.Endpoints.Localization;

namespace OAuth.Endpoints.Tests.Unit;

public sealed class RequestLocalizationTests
{
    [Fact]
    public void RegistersEnAndRuCulturesWithEnDefault()
    {
        var services = new ServiceCollection();
        services.AddOAuthEndpointsLocalization();
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;

        Assert.Contains(options.SupportedCultures!, culture => culture.Name == "en");
        Assert.Contains(options.SupportedCultures!, culture => culture.Name == "ru");
        Assert.Contains(options.SupportedUICultures!, culture => culture.Name == "en");
        Assert.Contains(options.SupportedUICultures!, culture => culture.Name == "ru");
        Assert.Equal("en", options.DefaultRequestCulture.Culture.Name);
    }

    [Fact]
    public void DefaultCulture_IsConfigurable()
    {
        var services = new ServiceCollection();
        services.AddOAuthEndpointsLocalization(defaultCulture: "ru");
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;

        Assert.Equal("ru", options.DefaultRequestCulture.Culture.Name);
        Assert.Equal("ru", options.DefaultRequestCulture.UICulture.Name);
    }

    [Fact]
    public void CalledTwice_DoesNotDuplicateCultures()
    {
        var services = new ServiceCollection();
        services.AddOAuthEndpointsLocalization();
        services.AddOAuthEndpointsLocalization();
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;

        Assert.Single(options.SupportedCultures!, culture => culture.Name == "en");
        Assert.Single(options.SupportedCultures!, culture => culture.Name == "ru");
    }

    [Fact]
    public void ConfigureCallback_AddsHostCultures()
    {
        var services = new ServiceCollection();
        services.AddOAuthEndpointsLocalization(
            defaultCulture: "ru",
            configure: options => options.SupportedCultures!.Add(new CultureInfo("de")));
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;

        Assert.Contains(options.SupportedCultures!, culture => culture.Name == "en");
        Assert.Contains(options.SupportedCultures!, culture => culture.Name == "ru");
        Assert.Contains(options.SupportedCultures!, culture => culture.Name == "de");
        Assert.Equal("ru", options.DefaultRequestCulture.Culture.Name);
    }
}
