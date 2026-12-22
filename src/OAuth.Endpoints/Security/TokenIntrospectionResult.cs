namespace OAuth.Endpoints.Security;

/// <summary>
/// Metadata returned by <see cref="ITokenIntrospectionService"/> for an active token.
/// A <see langword="null"/> result (or <see cref="Active"/> set to <see langword="false"/>)
/// produces the RFC 7662 <c>{"active": false}</c> response.
/// </summary>
public sealed class TokenIntrospectionResult
{
    /// <summary>Whether the token is currently active.</summary>
    public bool Active { get; init; } = true;

    /// <summary>Space-delimited list of scopes associated with the token.</summary>
    public string? Scope { get; init; }

    /// <summary>Client identifier of the token owner.</summary>
    public string? ClientId { get; init; }

    /// <summary>Human-readable identifier of the resource owner.</summary>
    public string? Username { get; init; }

    /// <summary>Token type, for example <c>Bearer</c>.</summary>
    public string? TokenType { get; init; }

    /// <summary>Expiration time as Unix time in seconds.</summary>
    public long? Exp { get; init; }

    /// <summary>Issued-at time as Unix time in seconds.</summary>
    public long? Iat { get; init; }

    /// <summary>Not-before time as Unix time in seconds.</summary>
    public long? Nbf { get; init; }

    /// <summary>Subject of the token.</summary>
    public string? Sub { get; init; }

    /// <summary>Audience of the token.</summary>
    public IReadOnlyList<string>? Audience { get; init; }

    /// <summary>Issuer of the token.</summary>
    public string? Issuer { get; init; }

    /// <summary>Unique identifier of the token.</summary>
    public string? Jti { get; init; }
}
