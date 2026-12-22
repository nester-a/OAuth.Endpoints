using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using OAuth.Endpoints.Logging;
using OAuth.Endpoints.Resources;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Http;

internal static class AuthorizationEndpoint
{
    private const string AuthorizationCodeGrantType = "authorization_code";

    internal static async Task<IResult> HandleGetAsync(HttpContext context, ILoggerFactory loggerFactory)
    {
        var logger = loggerFactory.CreateLogger(OAuthLogCategories.AuthorizationEndpoint);
        var services = context.RequestServices;
        var clientFactory = services.GetRequiredService<IClientPrincipalFactory>();
        var authenticator = services.GetService<IUserAuthenticator>();
        var renderer = services.GetRequiredService<ILoginPageRenderer>();
        var resourceIndicators = services.GetService<ResourceIndicatorProcessor>();
        var pkce = services.GetService<PkceProcessor>();
        var issuer = services.GetService<IssuerProvider>();

        if (authenticator is null)
        {
            logger.LogWarning("Authorization endpoint is not configured. Register IUserAuthenticator.");
            return NotConfigured();
        }

        var parameters = AuthorizationParameters.FromQuery(context.Request.Query);
        var validation = await ValidateAsync(parameters, clientFactory, pkce, resourceIndicators, context.RequestAborted)
            .ConfigureAwait(false);

        if (validation.Request is null)
        {
            logger.LogWarning(
                "Authorization request rejected with error '{Error}'.",
                validation.Error?.Error ?? OAuthErrors.InvalidRequest.Error);
            return ErrorResult(validation, issuer);
        }

        return await renderer.RenderAsync(context, validation.Request, error: null).ConfigureAwait(false);
    }

    internal static async Task<IResult> HandlePostAsync(HttpContext context, ILoggerFactory loggerFactory)
    {
        var logger = loggerFactory.CreateLogger(OAuthLogCategories.AuthorizationEndpoint);

        if (!context.Request.HasFormContentType)
        {
            logger.LogWarning(
                "Login form could not be read because the request is not application/x-www-form-urlencoded.");
            return new HtmlResult(
                ErrorPage(UiStrings.ErrorInvalidRequestTitle, UiStrings.ErrorFormContentType),
                StatusCodes.Status400BadRequest);
        }

        var services = context.RequestServices;
        var clientFactory = services.GetRequiredService<IClientPrincipalFactory>();
        var authenticator = services.GetService<IUserAuthenticator>();
        var renderer = services.GetRequiredService<ILoginPageRenderer>();
        var authorizationCodes = services.GetRequiredService<IAuthorizationCodeService>();
        var resourceIndicators = services.GetService<ResourceIndicatorProcessor>();
        var pkce = services.GetService<PkceProcessor>();
        var issuer = services.GetService<IssuerProvider>();

        if (authenticator is null)
        {
            logger.LogWarning("Authorization endpoint is not configured. Register IUserAuthenticator.");
            return NotConfigured();
        }

        IFormCollection form;
        try
        {
            form = await context.Request.ReadFormAsync(context.RequestAborted).ConfigureAwait(false);
        }
        catch (InvalidDataException)
        {
            logger.LogWarning("Login form could not be read.");
            return new HtmlResult(
                ErrorPage(UiStrings.ErrorInvalidRequestTitle, UiStrings.ErrorFormUnreadable),
                StatusCodes.Status400BadRequest);
        }

        var parameters = AuthorizationParameters.FromForm(form);
        var validation = await ValidateAsync(parameters, clientFactory, pkce, resourceIndicators, context.RequestAborted)
            .ConfigureAwait(false);

        if (validation.Request is null)
        {
            logger.LogWarning(
                "Authorization request rejected with error '{Error}'.",
                validation.Error?.Error ?? OAuthErrors.InvalidRequest.Error);
            return ErrorResult(validation, issuer);
        }

        if (form.ContainsKey("cancel"))
        {
            logger.LogInformation(
                "User denied the authorization request for client '{ClientId}'.",
                validation.Request.ClientId);
            return RedirectError(
                validation.Request.RedirectUri,
                OAuthErrors.AccessDenied,
                validation.Request.State,
                issuer);
        }

        var username = form["username"].ToString();
        var password = form["password"].ToString();
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            logger.LogInformation(
                "Login form submitted without credentials for client '{ClientId}'.",
                validation.Request.ClientId);
            return await renderer
                .RenderAsync(context, validation.Request, UiStrings.LoginCredentialsRequired)
                .ConfigureAwait(false);
        }

        var principal = await authenticator
            .ValidateAsync(username, password, context.RequestAborted)
            .ConfigureAwait(false);

        if (principal?.Identity is not ClaimsIdentity identity)
        {
            logger.LogInformation(
                "Login failed for client '{ClientId}'.",
                validation.Request.ClientId);
            return await renderer
                .RenderAsync(context, validation.Request, UiStrings.LoginInvalidCredentials)
                .ConfigureAwait(false);
        }

        var code = await authorizationCodes
            .IssueAsync(
                new AuthorizationCodeContext(
                    identity,
                    validation.Request.ClientId,
                    validation.Request.RedirectUri)
                {
                    Resources = validation.Request.Resources,
                    CodeChallenge = validation.Request.CodeChallenge,
                    CodeChallengeMethod = validation.Request.CodeChallengeMethod,
                },
                context.RequestAborted)
            .ConfigureAwait(false);

        logger.LogInformation(
            "Authorization code issued for client '{ClientId}'.",
            validation.Request.ClientId);
        return Redirect(validation.Request.RedirectUri, code, validation.Request.State, issuer);
    }

    private static async Task<ValidationResult> ValidateAsync(
        AuthorizationParameters parameters,
        IClientPrincipalFactory clientFactory,
        PkceProcessor? pkce,
        ResourceIndicatorProcessor? resourceIndicators,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(parameters.ClientId) ||
            string.IsNullOrWhiteSpace(parameters.RedirectUri) ||
            !IsValidRedirectUri(parameters.RedirectUri))
        {
            return ValidationResult.NoRedirect(OAuthErrors.InvalidRequest);
        }

        var client = await clientFactory
            .FindByIdAsync(parameters.ClientId, cancellationToken)
            .ConfigureAwait(false);

        if (client is null || !IsRegisteredRedirectUri(client, parameters.RedirectUri))
        {
            return ValidationResult.NoRedirect(OAuthErrors.InvalidRequest);
        }

        if (!string.Equals(parameters.ResponseType, "code", StringComparison.Ordinal))
        {
            return ValidationResult.Redirect(
                OAuthErrors.UnsupportedResponseType,
                parameters.RedirectUri,
                parameters.State);
        }

        if (client.AllowedGrantTypes?.Contains(AuthorizationCodeGrantType) != true)
        {
            return ValidationResult.Redirect(
                OAuthErrors.UnauthorizedClient,
                parameters.RedirectUri,
                parameters.State);
        }

        string? codeChallenge = null;
        string? codeChallengeMethod = null;
        if (pkce is not null)
        {
            var pkceResult = pkce.Validate(parameters.CodeChallenge, parameters.CodeChallengeMethod);
            if (!pkceResult.IsValid)
            {
                return ValidationResult.Redirect(
                    pkceResult.Error ?? OAuthErrors.InvalidRequest,
                    parameters.RedirectUri,
                    parameters.State);
            }

            codeChallenge = pkceResult.CodeChallenge;
            codeChallengeMethod = pkceResult.CodeChallengeMethod;
        }

        IReadOnlyList<string> resources = [];
        if (resourceIndicators is not null)
        {
            var resourceResult = await resourceIndicators
                .BindAsync(
                    parameters.Resources,
                    parameters.ClientId,
                    AuthorizationCodeGrantType,
                    cancellationToken)
                .ConfigureAwait(false);

            if (!resourceResult.IsValid)
            {
                return ValidationResult.Redirect(
                    resourceResult.Error ?? OAuthErrors.InvalidTarget,
                    parameters.RedirectUri,
                    parameters.State);
            }

            resources = resourceResult.Resources;
        }

        return ValidationResult.Success(new AuthorizationRequest(
            parameters.ClientId,
            parameters.RedirectUri,
            parameters.State)
        {
            Resources = resources,
            CodeChallenge = codeChallenge,
            CodeChallengeMethod = codeChallengeMethod,
        });
    }

    private static bool IsValidRedirectUri(string redirectUri)
    {
        if (!Uri.TryCreate(redirectUri, UriKind.Absolute, out var uri))
        {
            return false;
        }

        return (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
               string.IsNullOrEmpty(uri.Fragment);
    }

    private static bool IsRegisteredRedirectUri(ClientPrincipal client, string redirectUri)
    {
        return client.RedirectUris?.Any(uri =>
            string.Equals(uri.OriginalString, redirectUri, StringComparison.Ordinal)) == true;
    }

    private static IResult ErrorResult(ValidationResult validation, IssuerProvider? issuer)
    {
        if (validation.RedirectUri is not null)
        {
            return RedirectError(
                validation.RedirectUri,
                validation.Error ?? OAuthErrors.InvalidRequest,
                validation.State,
                issuer);
        }

        return new HtmlResult(
            ErrorPage(UiStrings.ErrorInvalidAuthorizationTitle, UiStrings.ErrorInvalidAuthorizationMessage),
            StatusCodes.Status400BadRequest);
    }

    private static IResult Redirect(
        string redirectUri,
        string code,
        string? state,
        IssuerProvider? issuer)
    {
        var parameters = new Dictionary<string, string?>(3)
        {
            ["code"] = code,
        };

        AddIssuer(parameters, issuer);

        if (!string.IsNullOrEmpty(state))
        {
            parameters["state"] = state;
        }

        return new OAuthRedirectResult(QueryHelpers.AddQueryString(redirectUri, parameters));
    }

    private static IResult RedirectError(
        string redirectUri,
        OAuthError error,
        string? state,
        IssuerProvider? issuer)
    {
        var parameters = new Dictionary<string, string?>(4)
        {
            ["error"] = error.Error,
        };

        if (!string.IsNullOrEmpty(error.ErrorDescription))
        {
            parameters["error_description"] = error.ErrorDescription;
        }

        AddIssuer(parameters, issuer);

        if (!string.IsNullOrEmpty(state))
        {
            parameters["state"] = state;
        }

        return new OAuthRedirectResult(QueryHelpers.AddQueryString(redirectUri, parameters));
    }

    private static void AddIssuer(Dictionary<string, string?> parameters, IssuerProvider? issuer)
    {
        if (issuer?.Issuer is { Length: > 0 } value)
        {
            parameters["iss"] = value;
        }
    }

    private static IResult NotConfigured()
    {
        return new HtmlResult(
            ErrorPage(UiStrings.ErrorNotConfiguredTitle, UiStrings.ErrorNotConfiguredMessage),
            StatusCodes.Status501NotImplemented);
    }

    private static string ErrorPage(string title, string message)
    {
        var encoder = HtmlEncoding.Encoder;
        return $"<h1>{encoder.Encode(title)}</h1><p>{encoder.Encode(message)}</p>";
    }

    private sealed record AuthorizationParameters(
        string? ClientId,
        string? RedirectUri,
        string? ResponseType,
        string? State,
        StringValues Resources,
        string? CodeChallenge,
        string? CodeChallengeMethod)
    {
        public static AuthorizationParameters FromQuery(IQueryCollection query)
        {
            return new AuthorizationParameters(
                Value(query["client_id"]),
                Value(query["redirect_uri"]),
                Value(query["response_type"]),
                Value(query["state"]),
                query["resource"],
                Value(query["code_challenge"]),
                Value(query["code_challenge_method"]));
        }

        public static AuthorizationParameters FromForm(IFormCollection form)
        {
            return new AuthorizationParameters(
                Value(form["client_id"]),
                Value(form["redirect_uri"]),
                Value(form["response_type"]),
                Value(form["state"]),
                form["resource"],
                Value(form["code_challenge"]),
                Value(form["code_challenge_method"]));
        }

        private static string? Value(StringValues values)
        {
            var value = values.ToString();
            return value.Length == 0 ? null : value;
        }
    }

    private sealed record ValidationResult(
        AuthorizationRequest? Request,
        OAuthError? Error,
        string? RedirectUri,
        string? State)
    {
        public static ValidationResult Success(AuthorizationRequest request)
        {
            return new ValidationResult(request, null, null, request.State);
        }

        public static ValidationResult NoRedirect(OAuthError error)
        {
            return new ValidationResult(null, error, null, null);
        }

        public static ValidationResult Redirect(OAuthError error, string redirectUri, string? state)
        {
            return new ValidationResult(null, error, redirectUri, state);
        }
    }
}
