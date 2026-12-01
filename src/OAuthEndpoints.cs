using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using OAuth.Endpoints.Authentication;
using OAuth.Endpoints.Authorization;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Json;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;

namespace OAuth.Endpoints;

public static class OAuthEndpoints
{
    public static IEndpointRouteBuilder MapOAuthEndpoints(this IEndpointRouteBuilder builder)
    {
        var oauth = builder.MapGroup("/oauth");

        oauth.MapPost("/token", async (TokenRequest request, ClientPrincipal client, HandlersSet handlersSet) =>
        {
            if (!handlersSet.TryGetHandler(request.GrantType, out var handler))
            {
                return OAuthResultsFactory.CreteError(OAuthErrors.UnsupportedGrantType);
            }
            return await handler.HandleAsync(request).ConfigureAwait(false);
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
            return true;
        });
        services.AddTransient<OAuthBasicAuthenticationHandler>();

        // потом авторизацию
        services.AddSingleton<IAuthorizationHandler, AllowGrantTypeHandler>();
        services.Configure<AuthorizationOptions>(o => o.AddPolicy(AllowGrantTypeRequirement.PolicyName, policy =>
        {
            policy.AddRequirements(new AllowGrantTypeRequirement());
        }));

        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.TypeInfoResolverChain.Add(TokenRequestResolver.Instance);
        });

        TokenRequestResolver.Instance.AddDerivedGrantType<ClientCredentialsRequest>("client_credentials");

        services.AddScoped<IClientAccessor, DefaultClientAccessor>();
        return services;
    }
}
