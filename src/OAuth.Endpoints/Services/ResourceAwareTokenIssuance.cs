using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.BearerToken;

namespace OAuth.Endpoints.Services;

/// <summary>
/// Issues tokens, passing RFC 8707 resources to the factory when they were requested.
/// </summary>
internal static class ResourceAwareTokenIssuance
{
    public static Task<AccessTokenResponse> CreateTokenAsync(
        IAccessTokenFactory factory,
        ClaimsIdentity owner,
        IReadOnlyList<string> resources,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(resources);

        if (resources.Count == 0)
        {
            return factory.CreateTokenAsync(owner, cancellationToken);
        }

        if (factory is IResourceAwareAccessTokenFactory resourceAware)
        {
            return resourceAware.CreateTokenAsync(owner, resources, cancellationToken);
        }

        throw new InvalidOperationException(
            "The configured IAccessTokenFactory does not implement IResourceAwareAccessTokenFactory, " +
            "so RFC 8707 resource indicators cannot be honored. Register a resource-aware factory " +
            "or disable resource indicators.");
    }
}
