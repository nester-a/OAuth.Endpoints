using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Authorization;

/// <summary>
/// Converts authorization failures that carry an <see cref="OAuthFailureReason"/>
/// into OAuth JSON error responses and delegates all other results to the framework handler.
/// </summary>
public sealed class OAuthAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler fallback = new();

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
            return OAuthResultsFactory.CreteError(reason.Error).ExecuteAsync(context);
        }

        return fallback.HandleAsync(next, context, policy, authorizeResult);
    }
}
