using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using OAuth.Endpoints.Authentication;
using OAuth.Endpoints.Authorization;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Logging;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;

namespace OAuth.Endpoints;

/// <summary>
/// Extension methods for registering and mapping OAuth 2.0 endpoints.
/// </summary>
public static class OAuthEndpoints
{
    /// <summary>
    /// Maps the core OAuth endpoints: <c>POST /oauth/token</c> and <c>GET</c>/<c>POST /oauth/authorize</c>.
    /// </summary>
    /// <param name="builder">The endpoint route builder to map the endpoints on.</param>
    /// <returns>
    /// An <see cref="OAuthEndpointRouteBuilder"/> that can be used to map optional endpoints
    /// such as token introspection and revocation.
    /// </returns>
    /// <remarks>
    /// The host must call <see cref="AddOAuthEndpointsSupport"/> and use
    /// <c>UseAuthentication</c>/<c>UseAuthorization</c> before handling requests.
    /// </remarks>
    /// <example>
    /// <code>
    /// app.MapOAuthEndpoints()
    ///    .MapIntrospect()
    ///    .MapRevoke();
    /// </code>
    /// </example>
    public static OAuthEndpointRouteBuilder MapOAuthEndpoints(this IEndpointRouteBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var oauth = builder.MapGroup("/oauth");

        oauth.MapGet("/authorize", (Delegate)AuthorizationEndpoint.HandleGetAsync).AllowAnonymous();
        oauth.MapPost("/authorize", (Delegate)AuthorizationEndpoint.HandlePostAsync).AllowAnonymous();

        oauth.MapPost("/token", async (HttpContext httpContext, TokenRequestRegistry tokenRequests, HandlersSet handlersSet, ILoggerFactory loggerFactory) =>
        {
            var logger = loggerFactory.CreateLogger(OAuthLogCategories.TokenEndpoint);

            if (!httpContext.Request.HasFormContentType)
            {
                logger.LogWarning("Token request rejected: the request is not application/x-www-form-urlencoded.");
                return OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest);
            }

            var form = await httpContext.Request.ReadFormAsync(httpContext.RequestAborted).ConfigureAwait(false);
            var grantType = form["grant_type"].ToString();
            if (string.IsNullOrWhiteSpace(grantType))
            {
                logger.LogWarning("Token request rejected: grant_type is missing.");
                return OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest);
            }

            if (!handlersSet.TryGetHandler(grantType, out var handler))
            {
                logger.LogWarning(
                    "Token request rejected: unsupported grant_type '{GrantType}'.",
                    grantType);
                return OAuthResultsFactory.CreteError(OAuthErrors.UnsupportedGrantType);
            }

            if (!tokenRequests.TryCreate(grantType, form, out var request))
            {
                logger.LogWarning(
                    "Token request rejected: no binder registered for grant_type '{GrantType}'.",
                    grantType);
                return OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest);
            }

            var result = await handler.HandleAsync(request, httpContext.RequestAborted).ConfigureAwait(false);
            var clientId = (httpContext.User as ClientPrincipal)?.Identity?.ClientId;
            var error = result.Data.TryGetValue("error", out var errorValue) ? errorValue as string : null;

            if (error is null)
            {
                logger.LogInformation(
                    "Access token issued for client '{ClientId}' with grant_type '{GrantType}'.",
                    clientId,
                    grantType);
            }
            else if (string.Equals(error, "invalid_grant", StringComparison.Ordinal))
            {
                logger.LogInformation(
                    "Token request failed for client '{ClientId}' with grant_type '{GrantType}': {Error}.",
                    clientId,
                    grantType,
                    error);
            }
            else
            {
                logger.LogWarning(
                    "Token request rejected for client '{ClientId}' with grant_type '{GrantType}': {Error}.",
                    clientId,
                    grantType,
                    error);
            }

            return result;
        }).RequireAuthorization(new AuthorizeAttribute() { Policy = AllowGrantTypeRequirement.PolicyName });

        return new OAuthEndpointRouteBuilder(builder);
    }

    /// <summary>
    /// Registers the services required by the OAuth endpoints.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection instance.</returns>
    /// <remarks>
    /// Registers the <c>OAuthBasic</c> authentication scheme, the <c>AllowGrantType</c> and
    /// <c>RequireClient</c> authorization policies, token-request handlers, and the default
    /// authorization-code and login-page services. The host must still register
    /// <see cref="IClientPrincipalFactory"/>, <see cref="IAccessTokenFactory"/>, and the
    /// validators it exposes.
    /// </remarks>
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
