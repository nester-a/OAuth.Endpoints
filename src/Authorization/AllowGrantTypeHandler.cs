using Microsoft.AspNetCore.Authorization;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Authorization
{
    public class AllowGrantTypeHandler : AuthorizationHandler<AllowGrantTypeRequirement>
    {
        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AllowGrantTypeRequirement requirement)
        {
            if(context.Resource is not HttpContext http || context.User is not ClientPrincipal client)
            {
                return;
            }
            var form = await http.Request.ReadFormAsync().ConfigureAwait(false);
            if (!form.TryGetValue("grant_type", out var gt))
            {
                // TODO: нужно тут, как-то выбросить нормальную ошибку
                context.Fail(new AuthorizationFailureReason(this, ""));
                return;
            }
            var grantType = gt.ToString();


            if (client.AllowedGrantTypes?.Count > 0 && client.AllowedGrantTypes.Contains(grantType))
                context.Succeed(requirement);
            else
                // TODO: добавить ошибку
                context.Fail();
        }
    }
}