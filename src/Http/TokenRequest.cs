using Microsoft.AspNetCore.Http;

namespace OAuth.Endpoints.Http;

/// <summary>
/// Base type for requests sent to the token endpoint.
/// </summary>
public abstract class TokenRequest
{
    /// <summary>
    /// Gets or sets the grant type that was used to bind the request.
    /// </summary>
    public string GrantType { get; set; } = string.Empty;
}

/// <summary>
/// Request for the <c>client_credentials</c> grant.
/// </summary>
public class ClientCredentialsRequest : TokenRequest
{
    /// <summary>
    /// Binds a <c>client_credentials</c> request from the form.
    /// </summary>
    /// <param name="form">The submitted form.</param>
    /// <returns>A new request instance.</returns>
    public static ClientCredentialsRequest? Bind(IFormCollection form)
    {
        return new ClientCredentialsRequest();
    }
}
