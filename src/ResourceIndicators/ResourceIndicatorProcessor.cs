using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints;

/// <summary>
/// Parses and validates RFC 8707 resource indicators for the current request.
/// Registered only when <see cref="OAuthEndpointsServicesBuilder.WithResourceIndicators"/> is used.
/// </summary>
internal sealed class ResourceIndicatorProcessor
{
    private const string RefreshTokenGrantType = "refresh_token";

    private readonly ResourceIndicatorOptions options;
    private readonly IResourceIndicatorValidator validator;

    public ResourceIndicatorProcessor(
        IOptions<ResourceIndicatorOptions> options,
        IResourceIndicatorValidator validator)
    {
        this.options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        this.validator = validator ?? throw new ArgumentNullException(nameof(validator));
    }

    public async ValueTask<ResourceIndicatorValidationResult> BindAsync(
        StringValues values,
        string clientId,
        string? grantType,
        CancellationToken cancellationToken)
    {
        var parsed = new List<string>(values.Count);
        foreach (var value in values)
        {
            // Empty and whitespace-only values are sent by Swagger UI and many HTTP clients
            // for optional form fields; they are not considered resource indicators.
            if (value is null || string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            parsed.Add(value);
        }

        if (parsed.Count == 0)
        {
            var required = options.RequireResource ||
                (grantType is not null && options.RequireResourceGrantTypes.Contains(grantType));
            return required
                ? ResourceIndicatorValidationResult.Invalid("The resource parameter is required.")
                : ResourceIndicatorValidationResult.Valid([]);
        }

        if (grantType is not null && options.RejectResourceGrantTypes.Contains(grantType))
        {
            return ResourceIndicatorValidationResult.Invalid(
                OAuthErrors.InvalidRequest,
                $"The resource parameter is not supported for the '{grantType}' grant.");
        }

        if (!options.AllowMultiple && parsed.Count > 1)
        {
            return ResourceIndicatorValidationResult.Invalid(
                "Multiple resource parameters are not allowed.");
        }

        var resources = new List<string>(parsed.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var value in parsed)
        {
            if (seen.Add(value))
            {
                resources.Add(value);
            }
        }

        if (options.RejectUnverifiedRefreshResources &&
            string.Equals(grantType, RefreshTokenGrantType, StringComparison.Ordinal))
        {
            return ResourceIndicatorValidationResult.Invalid(
                "Resource indicators cannot be verified for the refresh_token grant.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        return await validator
            .ValidateAsync(
                new ResourceIndicatorValidationContext(clientId, grantType, resources),
                cancellationToken)
            .ConfigureAwait(false);
    }
}
