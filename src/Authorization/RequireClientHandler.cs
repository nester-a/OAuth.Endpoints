using Microsoft.AspNetCore.Authorization;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Authorization;

/// <summary>
/// Authorizes requests whose user is a <see cref="ClientPrincipal"/>.
/// </summary>
public sealed class RequireClientHandler : AuthorizationHandler<RequireClientRequirement>
{
    /// <inheritdoc />
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        RequireClientRequirement requirement)
    {
        if (context.User is ClientPrincipal)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
