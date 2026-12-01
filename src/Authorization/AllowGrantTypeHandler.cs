using Microsoft.AspNetCore.Authorization;
using OAuth.Endpoints.Http;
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
            if (!http.Request.HasFormContentType)
            {
                context.Fail(new OAuthFailureReason(OAuthErrors.InvalidRequest, this, OAuthErrors.InvalidRequest!.ErrorDescription));
                return;
            }

            var form = await http.Request.ReadFormAsync(http.RequestAborted).ConfigureAwait(false);
            if (!form.TryGetValue("grant_type", out var gt))
            {
                context.Fail(new OAuthFailureReason(OAuthErrors.InvalidRequest, this, OAuthErrors.InvalidRequest!.ErrorDescription));
                return;
            }
            var grantType = gt.ToString();


            if (client.AllowedGrantTypes?.Count > 0 && client.AllowedGrantTypes.Contains(grantType))
                context.Succeed(requirement);
            else
                context.Fail(new OAuthFailureReason(OAuthErrors.UnauthorizedClient, this, OAuthErrors.UnauthorizedClient!.ErrorDescription));
        }
    }
}