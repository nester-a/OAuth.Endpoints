using System.Globalization;
using Microsoft.AspNetCore.Http;
using OAuth.Endpoints.Resources;

namespace OAuth.Endpoints.Http;

/// <summary>
/// Renders the default minimal HTML login page used by the authorization endpoint.
/// </summary>
public sealed class DefaultLoginPageRenderer : ILoginPageRenderer
{
    /// <inheritdoc />
    public Task<IResult> RenderAsync(
        HttpContext context,
        AuthorizationRequest request,
        string? error)
    {
        return Task.FromResult<IResult>(new HtmlResult(BuildHtml(context, request, error)));
    }

    private static string BuildHtml(
        HttpContext context,
        AuthorizationRequest request,
        string? error)
    {
        var encoder = HtmlEncoding.Encoder;
        var culture = CultureInfo.CurrentUICulture;
        var lang = culture.TwoLetterISOLanguageName;
        if (string.IsNullOrEmpty(lang) || string.Equals(lang, "iv", StringComparison.Ordinal))
        {
            lang = "en";
        }

        var direction = culture.TextInfo.IsRightToLeft ? "rtl" : "ltr";
        var action = encoder.Encode((context.Request.PathBase + context.Request.Path).ToString());
        var clientId = encoder.Encode(request.ClientId);
        var redirectUri = encoder.Encode(request.RedirectUri);
        var title = encoder.Encode(UiStrings.LoginTitle);
        var heading = encoder.Encode(UiStrings.LoginHeading);
        var username = encoder.Encode(UiStrings.LoginUsername);
        var password = encoder.Encode(UiStrings.LoginPassword);
        var signIn = encoder.Encode(UiStrings.LoginSignIn);
        var cancel = encoder.Encode(UiStrings.LoginCancel);
        var continueTo = UiStrings.Format(
            nameof(UiStrings.LoginContinueTo),
            $"<strong>{clientId}</strong>");
        var errorHtml = string.IsNullOrEmpty(error)
            ? string.Empty
            : $"<p class=\"error\">{encoder.Encode(error)}</p>";
        var stateInput = request.State is null
            ? string.Empty
            : $"<input type=\"hidden\" name=\"state\" value=\"{encoder.Encode(request.State)}\" />";
        var resourceInputs = string.Concat(request.Resources.Select(resource =>
            $"<input type=\"hidden\" name=\"resource\" value=\"{encoder.Encode(resource)}\" />"));
        var pkceInputs = string.Empty;
        if (!string.IsNullOrEmpty(request.CodeChallenge))
        {
            var method = string.IsNullOrEmpty(request.CodeChallengeMethod)
                ? "S256"
                : request.CodeChallengeMethod;
            pkceInputs =
                $"<input type=\"hidden\" name=\"code_challenge\" value=\"{encoder.Encode(request.CodeChallenge)}\" />" +
                $"<input type=\"hidden\" name=\"code_challenge_method\" value=\"{encoder.Encode(method)}\" />";
        }

        return $$"""
<!DOCTYPE html>
<html lang="{{lang}}" dir="{{direction}}">
<head>
<meta charset="utf-8" />
<meta name="viewport" content="width=device-width, initial-scale=1" />
<title>{{title}}</title>
<style>
  body { font-family: system-ui, sans-serif; max-width: 24rem; margin: 4rem auto; padding: 0 1rem; }
  h1 { font-size: 1.5rem; }
  label { display: block; margin: 1rem 0 0.25rem; }
  input[type=text], input[type=password] { width: 100%; box-sizing: border-box; padding: 0.5rem; }
  button { margin-top: 1.5rem; padding: 0.6rem 1rem; width: 100%; }
  button.secondary { margin-top: 0.5rem; background: transparent; }
  .error { color: #b00020; }
  .hint { color: #555; }
</style>
</head>
<body>
<h1>{{heading}}</h1>
<p class="hint">{{continueTo}}</p>
{{errorHtml}}
<form method="post" action="{{action}}">
  <input type="hidden" name="response_type" value="code" />
  <input type="hidden" name="client_id" value="{{clientId}}" />
  <input type="hidden" name="redirect_uri" value="{{redirectUri}}" />
  {{stateInput}}
  {{resourceInputs}}
  {{pkceInputs}}
  <label for="username">{{username}}</label>
  <input id="username" name="username" type="text" autocomplete="username" required autofocus />
  <label for="password">{{password}}</label>
  <input id="password" name="password" type="password" autocomplete="current-password" required />
  <button type="submit">{{signIn}}</button>
  <button type="submit" name="cancel" value="1" formnovalidate class="secondary">{{cancel}}</button>
</form>
</body>
</html>
""";
    }
}
