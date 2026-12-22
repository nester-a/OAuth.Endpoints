using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OAuth.Endpoints.Logging;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Http;

internal static class RevocationEndpoint
{
    private static readonly HashSet<string> SupportedTokenTypeHints = new(StringComparer.Ordinal)
    {
        "access_token",
        "refresh_token",
    };

    internal static async Task<IResult> HandleAsync(HttpContext context, ILoggerFactory loggerFactory)
    {
        var logger = loggerFactory.CreateLogger(OAuthLogCategories.RevocationEndpoint);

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

        if (tokenTypeHint is not null && !SupportedTokenTypeHints.Contains(tokenTypeHint))
        {
            logger.LogWarning(
                "Unsupported token_type_hint '{TokenTypeHint}' for client '{ClientId}'.",
                tokenTypeHint,
                clientId);
            return OAuthResultsFactory.CreteError(OAuthErrors.UnsupportedTokenType);
        }

        var revocation = context.RequestServices.GetRequiredService<ITokenRevocationService>();
        var supported = await revocation
            .RevokeAsync(token, tokenTypeHint, clientId, context.RequestAborted)
            .ConfigureAwait(false);

        if (!supported)
        {
            logger.LogWarning(
                "Revocation service does not support token_type_hint '{TokenTypeHint}' for client '{ClientId}'.",
                tokenTypeHint,
                clientId);
            return OAuthResultsFactory.CreteError(OAuthErrors.UnsupportedTokenType);
        }

        logger.LogInformation(
            "Token revocation request processed for client '{ClientId}' with token_type_hint '{TokenTypeHint}'.",
            clientId,
            tokenTypeHint);

        return OAuthResultsFactory.CreateEmptyResult();
    }
}
