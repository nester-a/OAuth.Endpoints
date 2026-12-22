using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OAuth.Endpoints.Logging;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Http;

internal static class IntrospectionEndpoint
{
    internal static async Task<IResult> HandleAsync(HttpContext context, ILoggerFactory loggerFactory)
    {
        if (!context.Request.HasFormContentType)
        {
            return OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest);
        }

        IFormCollection form;
        try
        {
            form = await context.Request.ReadFormAsync(context.RequestAborted).ConfigureAwait(false);
        }
        catch (InvalidDataException)
        {
            return OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest);
        }

        var token = form["token"].ToString();
        if (string.IsNullOrWhiteSpace(token))
        {
            return OAuthResultsFactory.CreteError(OAuthErrors.InvalidRequest);
        }

        var tokenTypeHint = form["token_type_hint"].ToString();
        if (string.IsNullOrEmpty(tokenTypeHint))
        {
            tokenTypeHint = null;
        }

        var clientId = context.RequestServices
            .GetRequiredService<IClientAccessor>()
            .Client?.Identity?.ClientId;

        if (string.IsNullOrEmpty(clientId))
        {
            return OAuthResultsFactory.CreteError(OAuthErrors.InvalidClient);
        }

        var introspection = context.RequestServices.GetRequiredService<ITokenIntrospectionService>();
        var result = await introspection
            .IntrospectAsync(token, tokenTypeHint, clientId, context.RequestAborted)
            .ConfigureAwait(false);

        var logger = loggerFactory.CreateLogger(OAuthLogCategories.IntrospectionEndpoint);
        logger.LogDebug(
            "Introspection request for client '{ClientId}' with token_type_hint '{TokenTypeHint}' returned active={Active}.",
            clientId,
            tokenTypeHint,
            result?.Active == true);

        return OAuthResultsFactory.CreateIntrospectionResult(result);
    }
}
