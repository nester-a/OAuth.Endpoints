namespace OAuth.Endpoints;

/// <summary>
/// OpenAPI metadata values applied to the endpoints mapped by
/// <see cref="OAuthEndpoints.MapOAuthEndpoints"/>, <see cref="OAuthEndpointRouteBuilder"/>,
/// and their companions. The tag is applied to every OAuth endpoint; the names are used as
/// OpenAPI operation identifiers.
/// </summary>
public static class OAuthEndpointMetadata
{
    /// <summary>
    /// The OpenAPI tag applied to every OAuth endpoint.
    /// </summary>
    public const string Tag = "OAuth";

    /// <summary>
    /// The endpoint name of <c>POST /oauth/token</c>.
    /// </summary>
    public const string Token = "OAuthToken";

    /// <summary>
    /// The endpoint name of <c>GET /oauth/authorize</c>.
    /// </summary>
    public const string AuthorizeGet = "OAuthAuthorizeGet";

    /// <summary>
    /// The endpoint name of <c>POST /oauth/authorize</c>.
    /// </summary>
    public const string AuthorizePost = "OAuthAuthorizePost";

    /// <summary>
    /// The endpoint name of <c>POST /oauth/introspect</c>.
    /// </summary>
    public const string Introspect = "OAuthIntrospect";

    /// <summary>
    /// The endpoint name of <c>POST /oauth/revoke</c>.
    /// </summary>
    public const string Revoke = "OAuthRevoke";

    /// <summary>
    /// The endpoint name of <c>GET /.well-known/oauth-authorization-server</c>.
    /// </summary>
    public const string Metadata = "OAuthMetadata";
}
