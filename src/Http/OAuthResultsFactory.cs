using Microsoft.AspNetCore.Authentication.BearerToken;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Http;

/// <summary>
/// Creates standard OAuth response results.
/// </summary>
public static class OAuthResultsFactory
{
    /// <summary>
    /// Creates a successful token response.
    /// </summary>
    /// <param name="tokenResponse">The token issued by the host.</param>
    /// <returns>An <see cref="OAuthResult"/> with the token fields.</returns>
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

    /// <summary>
    /// Creates an RFC 7662 token introspection response.
    /// </summary>
    /// <param name="introspection">
    /// The active token metadata, or <see langword="null"/> when the token is not active.
    /// </param>
    /// <returns>
    /// A <c>200</c> result containing <c>active: true</c> and the available metadata,
    /// or <c>active: false</c> when <paramref name="introspection"/> is <see langword="null"/>
    /// or its <see cref="TokenIntrospectionResult.Active"/> property is <see langword="false"/>.
    /// </returns>
    public static OAuthResult CreateIntrospectionResult(TokenIntrospectionResult? introspection)
    {
        if (introspection is null || !introspection.Active)
        {
            return new OAuthResult(
                new Dictionary<string, object>(1) { { "active", false } },
                StatusCodes.Status200OK);
        }

        var dict = new Dictionary<string, object>(12) { { "active", true } };

        AddIfPresent(dict, "scope", introspection.Scope);
        AddIfPresent(dict, "client_id", introspection.ClientId);
        AddIfPresent(dict, "username", introspection.Username);
        AddIfPresent(dict, "token_type", introspection.TokenType);

        if (introspection.Exp is { } exp)
            dict.Add("exp", exp);

        if (introspection.Iat is { } iat)
            dict.Add("iat", iat);

        if (introspection.Nbf is { } nbf)
            dict.Add("nbf", nbf);

        AddIfPresent(dict, "sub", introspection.Sub);
        AddIfPresent(dict, "iss", introspection.Issuer);
        AddIfPresent(dict, "jti", introspection.Jti);

        if (introspection.Audience is { Count: > 0 } audience)
            dict.Add("aud", audience);

        return new OAuthResult(dict, StatusCodes.Status200OK);
    }

    /// <summary>
    /// Creates an empty response with the OAuth no-store cache headers.
    /// </summary>
    /// <param name="statusCode">The HTTP status code. The default is <c>200</c>.</param>
    /// <returns>A result that writes no body.</returns>
    public static IResult CreateEmptyResult(int statusCode = StatusCodes.Status200OK)
    {
        return new OAuthEmptyResult(statusCode);
    }

    /// <summary>
    /// Creates an OAuth error response.
    /// </summary>
    /// <param name="error">The error to serialize.</param>
    /// <param name="statusCode">The HTTP status code. The default is <c>400</c>.</param>
    /// <returns>An <see cref="OAuthResult"/> with the error fields.</returns>
    /// <remarks>
    /// The method name retains its historical spelling (<c>CreteError</c>) for backward compatibility.
    /// </remarks>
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

    private static void AddIfPresent(Dictionary<string, object> dict, string key, string? value)
    {
        if (!string.IsNullOrEmpty(value))
            dict.Add(key, value);
    }
}
