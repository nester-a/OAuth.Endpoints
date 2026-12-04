using Microsoft.AspNetCore.Authorization;

namespace OAuth.Endpoints.Authorization;

/// <summary>
/// Requires the request to be authenticated as an OAuth client.
/// Used by endpoints that do not consume a grant type, such as introspection and revocation.
/// </summary>
public sealed class RequireClientRequirement : IAuthorizationRequirement
{
    public const string PolicyName = "RequireClient";
}
