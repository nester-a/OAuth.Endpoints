using Microsoft.AspNetCore.Authorization;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;

namespace OAuth.Endpoints.Authorization
{
    /// <summary>
    /// Evaluates <see cref="AllowGrantTypeRequirement"/> against the request form.
    /// </summary>
    public class AllowGrantTypeHandler : AuthorizationHandler<AllowGrantTypeRequirement>
    {
        private readonly HandlersSet handlers;

        /// <summary>
        /// Initializes a new instance of the <see cref="AllowGrantTypeHandler"/> class.
        /// </summary>
        /// <param name="handlers">Registry of grant-type handlers.</param>
        public AllowGrantTypeHandler(HandlersSet handlers)
        {
            this.handlers = handlers;
        }

        /// <inheritdoc />
        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AllowGrantTypeRequirement requirement)
        {
            if(context.Resource is not HttpContext http || context.User is not ClientPrincipal client)
            {
                return;
            }
            if (!http.Request.HasFormContentType)
            {
                context.Fail(new OAuthFailureReason(OAuthErrors.InvalidRequest, this, OAuthErrors.InvalidRequest.ErrorDescription));
                return;
            }

            var form = await http.Request.ReadFormAsync(http.RequestAborted).ConfigureAwait(false);
            if (!form.TryGetValue("grant_type", out var gt))
            {
                context.Fail(new OAuthFailureReason(OAuthErrors.InvalidRequest, this, OAuthErrors.InvalidRequest.ErrorDescription));
                return;
            }
            var grantType = gt.ToString();

            if (!handlers.TryGetHandler(grantType, out _))
            {
                context.Fail(new OAuthFailureReason(OAuthErrors.UnsupportedGrantType, this, OAuthErrors.UnsupportedGrantType.ErrorDescription));
                return;
            }

            if (client.AllowedGrantTypes?.Contains(grantType) == true)
                context.Succeed(requirement);
            else
                context.Fail(new OAuthFailureReason(OAuthErrors.UnauthorizedClient, this, OAuthErrors.UnauthorizedClient.ErrorDescription));
        }
    }
}