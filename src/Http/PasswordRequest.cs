using Microsoft.AspNetCore.Http;

namespace OAuth.Endpoints.Http;

public class PasswordRequest : TokenRequest
{
    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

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
