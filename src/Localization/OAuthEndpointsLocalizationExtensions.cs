using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace OAuth.Endpoints.Localization;

/// <summary>
/// Extension methods that configure request localization for the OAuth endpoints.
/// </summary>
/// <remarks>
/// The library resolves UI strings and <c>error_description</c> values from
/// <see cref="CultureInfo.CurrentUICulture"/>; the satellite resources ship the
/// <c>en</c> and <c>ru</c> cultures. The host still has to call
/// <c>app.UseRequestLocalization()</c>.
/// </remarks>
public static class OAuthEndpointsLocalizationExtensions
{
    /// <summary>
    /// Adds the <c>en</c> and <c>ru</c> cultures supported by the library's UI resources to
    /// <see cref="RequestLocalizationOptions"/>. Existing culture registrations are kept.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="defaultCulture">
    /// The culture used when the request does not specify one. The default is <c>en</c>.
    /// </param>
    /// <param name="configure">
    /// An optional callback that runs after the library cultures are added, so the host can add
    /// more cultures or override the defaults.
    /// </param>
    /// <returns>The same service collection.</returns>
    /// <example>
    /// <code>
    /// services.AddOAuthEndpointsLocalization(defaultCulture: "ru");
    /// ...
    /// app.UseRequestLocalization();
    /// </code>
    /// </example>
    public static IServiceCollection AddOAuthEndpointsLocalization(
        this IServiceCollection services,
        string? defaultCulture = null,
        Action<RequestLocalizationOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<RequestLocalizationOptions>().Configure(options =>
        {
            AddCulture(options, "en");
            AddCulture(options, "ru");
            options.DefaultRequestCulture = new RequestCulture(defaultCulture ?? "en");
            configure?.Invoke(options);
        });

        return services;
    }

    private static void AddCulture(RequestLocalizationOptions options, string culture)
    {
        options.SupportedCultures ??= [];
        if (!options.SupportedCultures.Any(existing =>
                string.Equals(existing.Name, culture, StringComparison.OrdinalIgnoreCase)))
        {
            options.SupportedCultures.Add(new CultureInfo(culture));
        }

        options.SupportedUICultures ??= [];
        if (!options.SupportedUICultures.Any(existing =>
                string.Equals(existing.Name, culture, StringComparison.OrdinalIgnoreCase)))
        {
            options.SupportedUICultures.Add(new CultureInfo(culture));
        }
    }
}
