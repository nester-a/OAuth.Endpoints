using Microsoft.AspNetCore.Authorization;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;
using OAuth.Endpoints.Types;

namespace OAuth.Endpoints;
public static class OAuthEndpoints
{
    public static IEndpointRouteBuilder MapOAuthEndpoints(this IEndpointRouteBuilder builder)
    {
        var oauth = builder.MapGroup("/oauth")
            .RequireAuthorization(new AuthorizeAttribute() { AuthenticationSchemes = "Basic" });

        oauth.MapPost("/token", async (TokenRequest request, ClientPrincipal client, BindersSet bindersSet, HandlersSet handlersSet) =>
        {
            if (!bindersSet.TryGetBinder(request.GrantType, out var binder) || !handlersSet.TryGetHandler(request.GrantType, out var handler))
            {
                return new ErrorResult(OAuthErrors.UnsupportedGrantType);
            }
            var gt = binder.Bind(request, client.ClientIdentity);
            if (gt.Error is not null)
            {
                return new ErrorResult(gt.Error);
            }
            return await handler.HandleAsync(gt);
        });

        return builder;
    }
}
