using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace OAuth.Endpoints;

/// <summary>
/// Implements the RFC 7636 Proof Key for Code Exchange (PKCE) rules.
/// </summary>
/// <remarks>
/// Hosts that replace <see cref="Security.IAuthorizationCodeService"/> with a custom
/// <see cref="Security.IPkceBoundAuthorizationCodeService"/> can use <see cref="Verify"/> to
/// validate the <c>code_verifier</c> against the challenge stored with the authorization code.
/// </remarks>
public static class Pkce
{
    /// <summary>
    /// The <c>S256</c> code challenge method.
    /// </summary>
    public const string S256 = "S256";

    /// <summary>
    /// The <c>plain</c> code challenge method.
    /// </summary>
    public const string Plain = "plain";

    /// <summary>
    /// Validates a code verifier or a code challenge: 43 to 128 characters from the RFC 7636
    /// <c>unreserved</c> set (<c>A-Z</c>, <c>a-z</c>, <c>0-9</c>, <c>-</c>, <c>.</c>, <c>_</c>, <c>~</c>).
    /// </summary>
    /// <param name="value">The code verifier or code challenge.</param>
    /// <returns><see langword="true"/> when the value is syntactically valid.</returns>
    public static bool IsValidCode(string value)
    {
        if (value.Length is < 43 or > 128)
        {
            return false;
        }

        foreach (var character in value)
        {
            if (!IsUnreserved(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Verifies a code verifier against the stored challenge and method.
    /// </summary>
    /// <param name="codeVerifier">The <c>code_verifier</c> supplied by the client.</param>
    /// <param name="codeChallenge">The challenge stored with the authorization code.</param>
    /// <param name="codeChallengeMethod">The method stored with the authorization code.</param>
    /// <returns><see langword="true"/> when the verifier matches the challenge.</returns>
    public static bool Verify(string? codeVerifier, string codeChallenge, string codeChallengeMethod)
    {
        if (string.IsNullOrEmpty(codeVerifier) || !IsValidCode(codeVerifier))
        {
            return false;
        }

        if (string.Equals(codeChallengeMethod, S256, StringComparison.Ordinal))
        {
            var hash = SHA256.HashData(Encoding.ASCII.GetBytes(codeVerifier));
            var computed = WebEncoders.Base64UrlEncode(hash);
            return FixedTimeEquals(computed, codeChallenge);
        }

        if (string.Equals(codeChallengeMethod, Plain, StringComparison.Ordinal))
        {
            return FixedTimeEquals(codeVerifier, codeChallenge);
        }

        return false;
    }

    internal static bool IsSupportedMethod(string method, bool allowPlain)
    {
        return string.Equals(method, S256, StringComparison.Ordinal) ||
               (allowPlain && string.Equals(method, Plain, StringComparison.Ordinal));
    }

    private static bool IsUnreserved(char value)
    {
        return (value is >= 'A' and <= 'Z') ||
               (value is >= 'a' and <= 'z') ||
               (value is >= '0' and <= '9') ||
               value is '-' or '.' or '_' or '~';
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(left),
            Encoding.UTF8.GetBytes(right));
    }
}
