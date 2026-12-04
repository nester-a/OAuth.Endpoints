using Microsoft.AspNetCore.Http;

namespace OAuth.Endpoints.Http;

/// <summary>
/// Request for the legacy <c>password</c> grant.
/// </summary>
public class PasswordRequest : TokenRequest
{
    /// <summary>
    /// Gets or sets the resource owner username.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the resource owner password.
    /// </summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Binds a <c>password</c> request from the form.
    /// </summary>
    /// <param name="form">The submitted form.</param>
    /// <returns>
    /// A new request instance, or <see langword="null"/> when <c>username</c> or <c>password</c> is missing.
    /// </returns>
    public static PasswordRequest? Bind(IFormCollection form)
    {
        var username = form["username"].ToString();
        var password = form["password"].ToString();

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            return null;
        }

        return new PasswordRequest
        {
            Username = username,
            Password = password,
        };
    }
}
