using Microsoft.AspNetCore.Http;

namespace OAuth.Endpoints.Http;

public sealed class AuthorizationCodeRequest : TokenRequest
{
    public string Code { get; set; } = string.Empty;

    public string RedirectUri { get; set; } = string.Empty;

    public static AuthorizationCodeRequest? Bind(IFormCollection form)
    {
        var code = form["code"].ToString();
        var redirectUri = form["redirect_uri"].ToString();

        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(redirectUri))
        {
            return null;
        }

        return new AuthorizationCodeRequest
        {
            Code = code,
            RedirectUri = redirectUri,
        };
    }
}
