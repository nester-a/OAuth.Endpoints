namespace OAuth.Endpoints;

/// <summary>
/// Validates the resource indicators requested by a client.
/// </summary>
/// <remarks>
/// Register a custom implementation before calling
/// <see cref="OAuthEndpointsServicesBuilder.WithResourceIndicators"/> to apply a client-specific
/// or deployment-specific allowlist. The default implementation only validates the URI syntax.
/// </remarks>
public interface IResourceIndicatorValidator
{
    /// <summary>
    /// Validates the requested resource indicators.
    /// </summary>
    /// <param name="context">The client, grant type, and requested resources.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// A valid result with the accepted resources (which may be a narrowed list), or an invalid
    /// result with a reason for rejecting the request.
    /// </returns>
    ValueTask<ResourceIndicatorValidationResult> ValidateAsync(
        ResourceIndicatorValidationContext context,
        CancellationToken cancellationToken = default);
}
