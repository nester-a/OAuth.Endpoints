using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using OAuth.Endpoints.Authentication;
using OAuth.Endpoints.Authorization;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;

namespace OAuth.Endpoints;

public static class OAuthEndpoints
{
    public static IEndpointRouteBuilder MapOAuthEndpoints(this IEndpointRouteBuilder builder)
    {
        var oauth = builder.MapGroup("/oauth");

        oauth.MapPost("/token", async (HttpContext httpContext, TokenRequestRegistry tokenRequests, HandlersSet handlersSet) =>
        {
            if (!httpContext.Request.HasFormContentType)
            {
                return OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest);
            }

            var form = await httpContext.Request.ReadFormAsync(httpContext.RequestAborted).ConfigureAwait(false);
            var grantType = form["grant_type"].ToString();
            if (string.IsNullOrWhiteSpace(grantType))
            {
                return OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest);
            }

            if (!handlersSet.TryGetHandler(grantType, out var handler))
            {
                return OAuthResultsFactory.CreteError(OAuthErrors.UnsupportedGrantType);
            }

            if (!tokenRequests.TryCreate(grantType, form, out var request))
            {
                return OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest);
            }

            return await handler.HandleAsync(request, httpContext.RequestAborted).ConfigureAwait(false);
        }).RequireAuthorization(new AuthorizeAttribute() { Policy = AllowGrantTypeRequirement.PolicyName });

        return builder;
    }

    public static IServiceCollection AddOAuthEndpointsSupport(this IServiceCollection services)
    {
        // сперва настраиваем аутентификацию
        services.Configure<AuthenticationOptions>(o =>
        {
            o.AddScheme(OAuthBasicAuthentication.SchemeName, scheme =>
            {
                scheme.HandlerType = typeof(OAuthBasicAuthenticationHandler);
            });
        });
        services.AddOptions<OAuthBasicSchemeOptions>(OAuthBasicAuthentication.SchemeName).Validate(o =>
        {
            o.Validate(OAuthBasicAuthentication.SchemeName);
            var expiration = o.PrincipalAbsoluteExpirationRelativeToNow;
            return expiration is null || expiration > TimeSpan.Zero;
        }, "PrincipalAbsoluteExpirationRelativeToNow must be greater than zero when configured.");
        services.AddTransient<OAuthBasicAuthenticationHandler>();

        // потом авторизацию
        services.AddSingleton<IAuthorizationHandler, AllowGrantTypeHandler>();
        services.Configure<AuthorizationOptions>(o => o.AddPolicy(AllowGrantTypeRequirement.PolicyName, policy =>
        {
            policy.AddRequirements(new AllowGrantTypeRequirement());
        }));

        var tokenRequestRegistry = new TokenRequestRegistry();
        tokenRequestRegistry.Register<ClientCredentialsRequest>("client_credentials", ClientCredentialsRequest.Bind);
        services.AddSingleton(tokenRequestRegistry);

        services.AddScoped<HandlersSet>();
        services.AddTokenRequestHandler<DefaultTokenRequestHandler>("client_credentials");

        services.AddScoped<IClientAccessor, DefaultClientAccessor>();
        return services;
    }
}
