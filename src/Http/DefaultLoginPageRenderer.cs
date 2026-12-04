using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Http;

namespace OAuth.Endpoints.Http;

public sealed class DefaultLoginPageRenderer : ILoginPageRenderer
{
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
        var encoder = HtmlEncoder.Default;
        var action = encoder.Encode((context.Request.PathBase + context.Request.Path).ToString());
        var clientId = encoder.Encode(request.ClientId);
        var redirectUri = encoder.Encode(request.RedirectUri);
        var errorHtml = string.IsNullOrEmpty(error)
            ? string.Empty
            : $"<p class=\"error\">{encoder.Encode(error)}</p>";
        var stateInput = request.State is null
            ? string.Empty
            : $"<input type=\"hidden\" name=\"state\" value=\"{encoder.Encode(request.State)}\" />";

        return $$"""
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8" />
<meta name="viewport" content="width=device-width, initial-scale=1" />
<title>Sign in</title>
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
<h1>Sign in</h1>
<p class="hint">Continue to <strong>{{clientId}}</strong>.</p>
{{errorHtml}}
<form method="post" action="{{action}}">
  <input type="hidden" name="response_type" value="code" />
  <input type="hidden" name="client_id" value="{{clientId}}" />
  <input type="hidden" name="redirect_uri" value="{{redirectUri}}" />
  {{stateInput}}
  <label for="username">Username</label>
  <input id="username" name="username" type="text" autocomplete="username" required autofocus />
  <label for="password">Password</label>
  <input id="password" name="password" type="password" autocomplete="current-password" required />
  <button type="submit">Sign in</button>
  <button type="submit" name="cancel" value="1" formnovalidate class="secondary">Cancel</button>
</form>
</body>
</html>
""";
    }
}
