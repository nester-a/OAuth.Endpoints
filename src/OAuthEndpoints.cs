using Microsoft.AspNetCore.Authorization;
using OAuth.Endpoints.Abstraction;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Services;
using OAuth.Endpoints.Types;

namespace OAuth.Endpoints;
public static class OAuthEndpoints
{
    public static IEndpointRouteBuilder MapOAuthEndpoints(this IEndpointRouteBuilder builder)
    {
        var oauth = builder.MapGroup("/oauth")
            .RequireAuthorization(new AuthorizeAttribute() { AuthenticationSchemes = "Basic" });

        var binders = new Dictionary<string, IGrantTypeBinder<IGrantType>>()
        {
            {"1", new DefaultGrantTypeBinder()},
        };
        var handlers = new Dictionary<string, IGrantTypeHandler>()
        {
            {"1", new DefaultGrantTypeHandler()},
        };

        oauth.MapPost("/token", async (TokenRequest request) =>
        {
            if (!binders.TryGetValue(request.GrantType, out var binder))
            {
                return new ErrorResult(new OAuthError());
            }
            var gt = binder.Bind(request);
            if (gt.Error is not null)
            {
                return new ErrorResult(gt.Error);
            }
            var handler = handlers[request.GrantType]!;
            return await handler.HandleAsync(gt);
        });

        return builder;
    }
}
