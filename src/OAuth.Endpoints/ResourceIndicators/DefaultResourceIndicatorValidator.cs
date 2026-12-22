namespace OAuth.Endpoints;

/// <summary>
/// Default resource indicator validator that checks the RFC 8707 URI syntax.
/// </summary>
internal sealed class DefaultResourceIndicatorValidator : IResourceIndicatorValidator
{
    /// <inheritdoc />
    public ValueTask<ResourceIndicatorValidationResult> ValidateAsync(
        ResourceIndicatorValidationContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();

        foreach (var resource in context.Resources)
        {
            var separator = resource.IndexOf(':');
            if (separator <= 0 || !Uri.CheckSchemeName(resource[..separator]))
            {
                return ValueTask.FromResult(ResourceIndicatorValidationResult.Invalid(
                    "The resource parameter must be an absolute URI."));
            }

            if (!Uri.TryCreate(resource, UriKind.Absolute, out var uri))
            {
                return ValueTask.FromResult(ResourceIndicatorValidationResult.Invalid(
                    "The resource parameter must be an absolute URI."));
            }

            if (!string.IsNullOrEmpty(uri.Fragment))
            {
                return ValueTask.FromResult(ResourceIndicatorValidationResult.Invalid(
                    "The resource parameter must not contain a fragment."));
            }
        }

        return ValueTask.FromResult(ResourceIndicatorValidationResult.Valid(context.Resources));
    }
}
