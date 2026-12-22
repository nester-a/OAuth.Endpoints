using Microsoft.Extensions.Options;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints;

/// <summary>
/// Validates the RFC 7636 parameters of authorization requests.
/// Registered only when <see cref="OAuthEndpointsServicesBuilder.WithPkce"/> is used.
/// </summary>
internal sealed class PkceProcessor
{
    private readonly PkceOptions options;

    public PkceProcessor(IOptions<PkceOptions> options)
    {
        this.options = options?.Value ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>
    /// Gets the code challenge methods the server advertises and accepts.
    /// </summary>
    public IReadOnlyList<string> SupportedMethods =>
        options.AllowPlain
            ? [Pkce.S256, Pkce.Plain]
            : [Pkce.S256];

    /// <summary>
    /// Validates the <c>code_challenge</c> and <c>code_challenge_method</c> parameters.
    /// </summary>
    public PkceValidationResult Validate(string? codeChallenge, string? codeChallengeMethod)
    {
        if (string.IsNullOrEmpty(codeChallenge))
        {
            return options.Required
                ? PkceValidationResult.Failure(OAuthErrors.PkceChallengeRequired)
                : PkceValidationResult.Skip();
        }

        if (!Pkce.IsValidCode(codeChallenge))
        {
            return PkceValidationResult.Failure(OAuthErrors.PkceChallengeInvalid);
        }

        // RFC 7636 section 4.3: an omitted method defaults to "plain".
        var method = string.IsNullOrEmpty(codeChallengeMethod)
            ? Pkce.Plain
            : codeChallengeMethod;

        return Pkce.IsSupportedMethod(method, options.AllowPlain)
            ? PkceValidationResult.Success(codeChallenge, method)
            : PkceValidationResult.Failure(OAuthErrors.PkceMethodUnsupported);
    }
}
