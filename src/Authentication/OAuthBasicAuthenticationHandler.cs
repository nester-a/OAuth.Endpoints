using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using OAuth.Endpoints.Http;
using OAuth.Endpoints.Security;

namespace OAuth.Endpoints.Authentication;

/// <summary>
/// Authenticates OAuth clients using the <c>client_secret_basic</c> method
/// defined by RFC 6749 and caches successfully authenticated principals.
/// </summary>
public class OAuthBasicAuthenticationHandler : AuthenticationHandler<OAuthBasicSchemeOptions>
{
    /// <summary>
    /// The realm reported in the <c>WWW-Authenticate</c> challenge.
    /// </summary>
    public const string Realm = "oauth";

    private const string AuthenticationHeaderPrefix = "Basic ";
    private readonly IMemoryCache memoryCache;
    private readonly IClientPrincipalFactory principalFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="OAuthBasicAuthenticationHandler"/> class.
    /// </summary>
    /// <param name="memoryCache">Cache used for authenticated client principals.</param>
    /// <param name="principalFactory">Factory that validates client credentials.</param>
    /// <param name="options">Monitor for the scheme options.</param>
    /// <param name="logger">Logger factory.</param>
    /// <param name="encoder">URL encoder.</param>
    public OAuthBasicAuthenticationHandler(
        IMemoryCache memoryCache,
        IClientPrincipalFactory principalFactory,
        IOptionsMonitor<OAuthBasicSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
        this.memoryCache = memoryCache;
        this.principalFactory = principalFactory;
    }

    /// <inheritdoc />
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderNames.Authorization, out var headerValues))
        {
            return AuthenticateResult.NoResult();
        }

        var header = headerValues.ToString();
        if (string.IsNullOrWhiteSpace(header) ||
            !header.StartsWith(AuthenticationHeaderPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var encodedCredentials = header[AuthenticationHeaderPrefix.Length..].Trim();
        if (encodedCredentials.Length == 0)
        {
            Logger.LogInformation("Client authentication failed.");
            return OAuthBasicAuthenticationFails.CredentialsAreNotValid;
        }

        var cacheExpiration = Options.PrincipalAbsoluteExpirationRelativeToNow;
        var cacheKey = cacheExpiration is { } expiration && expiration > TimeSpan.Zero
            ? CreateCacheKey(encodedCredentials)
            : null;

        if (cacheKey is not null &&
            memoryCache.TryGetValue<ClientPrincipal>(cacheKey, out var cachedPrincipal))
        {
            if (cachedPrincipal is not null)
            {
                Logger.LogInformation(
                    "Client '{ClientId}' authenticated successfully.",
                    cachedPrincipal.Identity?.ClientId);
                return AuthenticateResult.Success(new AuthenticationTicket(cachedPrincipal, Scheme.Name));
            }

            Logger.LogInformation("Client authentication failed.");
            return OAuthBasicAuthenticationFails.ClientNotFound;
        }

        string credentials;
        try
        {
            credentials = Encoding.UTF8.GetString(Convert.FromBase64String(encodedCredentials));
        }
        catch (FormatException)
        {
            Logger.LogInformation("Client authentication failed.");
            return OAuthBasicAuthenticationFails.CredentialsAreNotValid;
        }

        var separatorIndex = credentials.IndexOf(':', StringComparison.Ordinal);
        if (separatorIndex < 0)
        {
            Logger.LogInformation("Client authentication failed.");
            return OAuthBasicAuthenticationFails.MissingSeparator;
        }

        // RFC 6749 Appendix B: client_id/client_secret are form-urlencoded before Base64.
        var clientId = WebUtility.UrlDecode(credentials[..separatorIndex]) ?? string.Empty;
        var clientSecret = WebUtility.UrlDecode(credentials[(separatorIndex + 1)..]) ?? string.Empty;

        var principal = await principalFactory.CreatePrincipal(clientId, clientSecret, Options.ClaimsIssuer).ConfigureAwait(false);
        if (cacheKey is not null && cacheExpiration is { } ttl)
        {
            memoryCache.Set(cacheKey, principal, ttl);
        }

        if (principal is not null)
        {
            Logger.LogInformation(
                "Client '{ClientId}' authenticated successfully.",
                principal.Identity?.ClientId);
            return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
        }

        Logger.LogInformation("Client authentication failed.");
        return OAuthBasicAuthenticationFails.ClientNotFound;
    }

    private static string CreateCacheKey(string encodedCredentials)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(encodedCredentials));
        return Convert.ToHexString(hash);
    }

    /// <inheritdoc />
    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers[HeaderNames.WWWAuthenticate] = $"Basic realm=\"{Realm}\"";
        return OAuthResultsFactory.CreteError(OAuthErrors.InvalidClient, StatusCodes.Status401Unauthorized)
            .ExecuteAsync(Context);
    }

    /// <inheritdoc />
    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        return base.HandleForbiddenAsync(properties);
    }
}