using Microsoft.AspNetCore.Authorization;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Authorization;

public sealed class RequireClientHandler : AuthorizationHandler<RequireClientRequirement>
{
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
