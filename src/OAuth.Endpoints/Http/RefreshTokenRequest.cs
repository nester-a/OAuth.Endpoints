using Microsoft.AspNetCore.Http;

namespace OAuth.Endpoints.Http;

/// <summary>
/// Request for the <c>refresh_token</c> grant.
/// </summary>
public class RefreshTokenRequest : TokenRequest
{
    /// <summary>
    /// Gets or sets the refresh token to redeem.
    /// </summary>
    public string RefreshToken { get; set; } = string.Empty;

    /// <summary>
    /// Binds a <c>refresh_token</c> request from the form.
    /// </summary>
    /// <param name="form">The submitted form.</param>
    /// <returns>
    /// A new request instance, or <see langword="null"/> when <c>refresh_token</c> is missing.
    /// </returns>
    public static RefreshTokenRequest? Bind(IFormCollection form)
    {
        var refreshToken = form["refresh_token"].ToString();

        return string.IsNullOrWhiteSpace(refreshToken)
            ? null
            : new RefreshTokenRequest { RefreshToken = refreshToken };
    }
}
