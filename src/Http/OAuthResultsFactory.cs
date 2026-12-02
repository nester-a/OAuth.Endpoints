using Microsoft.AspNetCore.Authentication.BearerToken;

namespace OAuth.Endpoints.Http;

public static class OAuthResultsFactory
{
    public static OAuthResult CreateTokenResult(AccessTokenResponse tokenResponse)
    {
        var dict = new Dictionary<string, object>(4)
        {
            { "access_token", tokenResponse.AccessToken },
            { "expires_in", tokenResponse.ExpiresIn },
            { "token_type", tokenResponse.TokenType },
        };

        if (!string.IsNullOrEmpty(tokenResponse.RefreshToken ))
            dict.Add("refresh_token", tokenResponse.RefreshToken);

        return new OAuthResult(dict, StatusCodes.Status200OK);
    }

    public static OAuthResult CreteError(OAuthError error, int statusCode = StatusCodes.Status400BadRequest)
    {
        var dict = new Dictionary<string, object>(3)
        {
            { "error", error.Error },
        };

        if (!string.IsNullOrEmpty(error.ErrorDescription))
            dict.Add("error_description", error.ErrorDescription);

        if (!string.IsNullOrEmpty(error.ErrorUri))
            dict.Add("error_uri", error.ErrorUri);

        return new OAuthResult(dict, statusCode);
    }
}