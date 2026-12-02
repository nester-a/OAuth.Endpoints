using Microsoft.AspNetCore.Http;

namespace OAuth.Endpoints.Http;

public class RefreshTokenRequest : TokenRequest
{
    public string RefreshToken { get; set; } = string.Empty;

    public static RefreshTokenRequest? Bind(IFormCollection form)
    {
        var refreshToken = form["refresh_token"].ToString();

        return string.IsNullOrWhiteSpace(refreshToken)
            ? null
            : new RefreshTokenRequest { RefreshToken = refreshToken };
    }
}
