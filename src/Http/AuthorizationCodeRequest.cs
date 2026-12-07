using Microsoft.AspNetCore.Http;

namespace OAuth.Endpoints.Http;

/// <summary>
/// Request for the <c>authorization_code</c> grant.
/// </summary>
public sealed class AuthorizationCodeRequest : TokenRequest
{
    /// <summary>
    /// Gets or sets the authorization code to redeem.
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the redirect URI that was used in the authorization request.
    /// </summary>
    public string RedirectUri { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the RFC 7636 PKCE code verifier, or <see langword="null"/> when the token
    /// request does not contain one.
    /// </summary>
    public string? CodeVerifier { get; set; }

    /// <summary>
    /// Binds an <c>authorization_code</c> request from the form.
    /// </summary>
    /// <param name="form">The submitted form.</param>
    /// <returns>
    /// A new request instance, or <see langword="null"/> when <c>code</c> or <c>redirect_uri</c> is missing.
    /// </returns>
    public static AuthorizationCodeRequest? Bind(IFormCollection form)
    {
        var code = form["code"].ToString();
        var redirectUri = form["redirect_uri"].ToString();

        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(redirectUri))
        {
            return null;
        }

        var codeVerifier = form["code_verifier"].ToString();

        return new AuthorizationCodeRequest
        {
            Code = code,
            RedirectUri = redirectUri,
            CodeVerifier = string.IsNullOrEmpty(codeVerifier) ? null : codeVerifier,
        };
    }
}
