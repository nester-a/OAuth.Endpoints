using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OAuth.Endpoints.Authentication;
using OAuth.Endpoints.Authorization;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;

namespace OAuth.Endpoints;

public static class OAuthEndpoints
{
    public static OAuthEndpointRouteBuilder MapOAuthEndpoints(this IEndpointRouteBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var oauth = builder.MapGroup("/oauth");

        oauth.MapGet("/authorize", (Delegate)AuthorizationEndpoint.HandleGetAsync).AllowAnonymous();
        oauth.MapPost("/authorize", (Delegate)AuthorizationEndpoint.HandlePostAsync).AllowAnonymous();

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

        return new OAuthEndpointRouteBuilder(builder);
    }

    public static IServiceCollection AddOAuthEndpointsSupport(this IServiceCollection services)
    {
        // сперва настраиваем аутентификацию
        services.AddAuthentication(OAuthBasicAuthentication.SchemeName)
            .AddScheme<OAuthBasicSchemeOptions, OAuthBasicAuthenticationHandler>(
                OAuthBasicAuthentication.SchemeName,
                _ => { });

        services.AddOptions<OAuthBasicSchemeOptions>(OAuthBasicAuthentication.SchemeName).Validate(o =>
        {
            var expiration = o.PrincipalAbsoluteExpirationRelativeToNow;
            return expiration is null || expiration > TimeSpan.Zero;
        }, "PrincipalAbsoluteExpirationRelativeToNow must be greater than zero when configured.");

        // потом авторизацию
        services.AddAuthorization(options =>
        {
            options.AddPolicy(AllowGrantTypeRequirement.PolicyName, policy =>
            {
                policy.AddRequirements(new AllowGrantTypeRequirement());
            });
            options.AddPolicy(RequireClientRequirement.PolicyName, policy =>
            {
                policy.AddRequirements(new RequireClientRequirement());
            });
        });
        services.AddScoped<IAuthorizationHandler, AllowGrantTypeHandler>();
        services.AddScoped<IAuthorizationHandler, RequireClientHandler>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, OAuthAuthorizationMiddlewareResultHandler>();

        services.AddMemoryCache();
        services.AddHttpContextAccessor();

        services.AddTokenRequestGrant<ClientCredentialsRequest, DefaultTokenRequestHandler>(
            "client_credentials", ClientCredentialsRequest.Bind);
        services.AddTokenRequestGrant<PasswordRequest, PasswordTokenRequestHandler>(
            "password", PasswordRequest.Bind);
        services.AddTokenRequestGrant<RefreshTokenRequest, RefreshTokenRequestHandler>(
            "refresh_token", RefreshTokenRequest.Bind);
        services.AddTokenRequestGrant<AuthorizationCodeRequest, AuthorizationCodeTokenRequestHandler>(
            "authorization_code", AuthorizationCodeRequest.Bind);

        services.TryAddSingleton<TimeProvider>(TimeProvider.System);
        services.TryAddSingleton<IAuthorizationCodeService, InMemoryAuthorizationCodeService>();
        services.TryAddSingleton<ILoginPageRenderer, DefaultLoginPageRenderer>();

        services.AddSingleton<TokenRequestRegistry>(provider =>
        {
            var registry = new TokenRequestRegistry();
            foreach (var registration in provider.GetServices<TokenRequestGrantRegistration>())
            {
                registry.Register(registration.GrantType, registration.Binder);
            }

            return registry;
        });

        services.AddScoped<HandlersSet>();

        services.AddScoped<IClientAccessor, DefaultClientAccessor>();
        return services;
    }
}
