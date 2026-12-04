using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Authorization;

/// <summary>
/// Converts authorization failures that carry an <see cref="OAuthFailureReason"/>
/// into OAuth JSON error responses and delegates all other results to the framework handler.
/// </summary>
public sealed class OAuthAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler fallback = new();
    private readonly ILogger<OAuthAuthorizationMiddlewareResultHandler> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="OAuthAuthorizationMiddlewareResultHandler"/> class
    /// without logging.
    /// </summary>
    public OAuthAuthorizationMiddlewareResultHandler()
        : this(NullLogger<OAuthAuthorizationMiddlewareResultHandler>.Instance)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="OAuthAuthorizationMiddlewareResultHandler"/> class.
    /// </summary>
    /// <param name="logger">Logger used for OAuth policy failures.</param>
    public OAuthAuthorizationMiddlewareResultHandler(ILogger<OAuthAuthorizationMiddlewareResultHandler> logger)
    {
        this.logger = logger ?? NullLogger<OAuthAuthorizationMiddlewareResultHandler>.Instance;
    }

    /// <summary>
    /// Handles the result of the authorization middleware.
    /// </summary>
    /// <param name="next">The next request delegate.</param>
    /// <param name="context">The current HTTP context.</param>
    /// <param name="policy">The evaluated authorization policy.</param>
    /// <param name="authorizeResult">The authorization result.</param>
    /// <returns>A task that completes when the response has been written.</returns>
    public Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden &&
            authorizeResult.AuthorizationFailure?.FailureReasons
                .OfType<OAuthFailureReason>()
                .FirstOrDefault() is { } reason)
        {
            var clientId = (context.User as ClientPrincipal)?.Identity?.ClientId;
            logger.LogWarning(
                "Authorization failed with OAuth error '{Error}' for client '{ClientId}'.",
                reason.Error.Error,
                clientId);
            return OAuthResultsFactory.CreteError(reason.Error).ExecuteAsync(context);
        }

        return fallback.HandleAsync(next, context, policy, authorizeResult);
    }
}
