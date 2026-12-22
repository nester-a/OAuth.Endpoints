using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace OAuth.Endpoints.OpenApi;

/// <summary>
/// Reusable OpenAPI schemas for the OAuth endpoint responses.
/// </summary>
internal static class OAuthOpenApiSchemas
{
    /// <summary>
    /// Gets the schema of a token endpoint success response (RFC 6749, Section 5.1).
    /// </summary>
    public static OpenApiSchema TokenResponse { get; } = new()
    {
        Type = JsonSchemaType.Object,
        Required = new HashSet<string> { "access_token", "token_type", "expires_in" },
        Properties = new Dictionary<string, IOpenApiSchema>
        {
            ["access_token"] = String("The access token issued by the authorization server."),
            ["token_type"] = String("The type of the token issued; the value is case-insensitive."),
            ["expires_in"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Integer,
                Description = "The lifetime in seconds of the access token.",
            },
            ["refresh_token"] = String("The refresh token, issued when the grant produces one."),
            ["scope"] = String("The scope of the access token, when scopes are supported."),
        },
        Examples =
        [
            new JsonObject
            {
                ["access_token"] = "2YotnFZFEjr1zCsicMWpAA",
                ["token_type"] = "Bearer",
                ["expires_in"] = 3600,
            },
        ],
    };

    /// <summary>
    /// Gets the schema of an OAuth error response (RFC 6749, Section 5.2).
    /// </summary>
    public static OpenApiSchema OAuthError { get; } = new()
    {
        Type = JsonSchemaType.Object,
        Required = new HashSet<string> { "error" },
        Properties = new Dictionary<string, IOpenApiSchema>
        {
            ["error"] = String("The OAuth error code, for example invalid_client, invalid_grant, " +
                "invalid_request, invalid_target, unauthorized_client, unsupported_grant_type."),
            ["error_description"] = String("A human-readable description of the error."),
            ["error_uri"] = String("A URI identifying a web page with information about the error."),
        },
        Examples =
        [
            new JsonObject
            {
                ["error"] = "invalid_grant",
                ["error_description"] = "The provided authorization grant is invalid.",
            },
        ],
    };

    /// <summary>
    /// Gets the schema of a token introspection response (RFC 7662, Section 2.2).
    /// </summary>
    public static OpenApiSchema IntrospectionResponse { get; } = new()
    {
        Type = JsonSchemaType.Object,
        Required = new HashSet<string> { "active" },
        Properties = new Dictionary<string, IOpenApiSchema>
        {
            ["active"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Boolean,
                Description = "Whether the presented token is currently active.",
            },
            ["scope"] = String("The scopes associated with the token."),
            ["client_id"] = String("The identifier of the client to which the token was issued."),
            ["username"] = String("The resource owner the token was issued to."),
            ["token_type"] = String("The type of the presented token."),
            ["exp"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Description = "The expiration timestamp (seconds since epoch)." },
            ["iat"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Description = "The issued-at timestamp (seconds since epoch)." },
            ["nbf"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Description = "The not-before timestamp (seconds since epoch)." },
            ["sub"] = String("The subject of the token."),
            ["aud"] = String("The intended audience of the token."),
            ["iss"] = String("The issuer of the token."),
            ["jti"] = String("The unique identifier of the token."),
        },
        Examples =
        [
            new JsonObject
            {
                ["active"] = true,
                ["client_id"] = "client",
                ["token_type"] = "Bearer",
                ["exp"] = 1700000000,
            },
        ],
    };

    /// <summary>
    /// Gets the schema of an authorization server metadata document (RFC 8414).
    /// </summary>
    public static OpenApiSchema MetadataResponse { get; } = new()
    {
        Type = JsonSchemaType.Object,
        Properties = new Dictionary<string, IOpenApiSchema>
        {
            ["issuer"] = String("The authorization server issuer identifier."),
            ["authorization_endpoint"] = String("The authorization endpoint URL."),
            ["token_endpoint"] = String("The token endpoint URL."),
            ["introspection_endpoint"] = String("The introspection endpoint URL, when mapped."),
            ["revocation_endpoint"] = String("The revocation endpoint URL, when mapped."),
            ["grant_types_supported"] = String("The supported grant types."),
            ["response_types_supported"] = String("The supported authorization response types."),
            ["token_endpoint_auth_methods_supported"] = String("The supported token endpoint authentication methods."),
            ["code_challenge_methods_supported"] = String("The supported PKCE code challenge methods."),
            ["authorization_response_iss_parameter_supported"] = String(
                "Whether the iss authorization response parameter (RFC 9207) is supported."),
        },
    };

    /// <summary>
    /// Creates an <c>application/x-www-form-urlencoded</c> request body with the given fields.
    /// </summary>
    /// <param name="properties">The form field schemas.</param>
    /// <param name="required">The names of the required form fields.</param>
    /// <param name="description">The request body description.</param>
    /// <returns>The request body.</returns>
    public static OpenApiRequestBody FormBody(
        IReadOnlyDictionary<string, IOpenApiSchema> properties,
        IEnumerable<string> required,
        string description)
    {
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema>(properties),
            Required = new HashSet<string>(required),
        };

        return new OpenApiRequestBody
        {
            Description = description,
            Required = true,
            Content = new Dictionary<string, IOpenApiMediaType>
            {
                ["application/x-www-form-urlencoded"] = new OpenApiMediaType { Schema = schema },
            },
        };
    }

    /// <summary>
    /// Creates a string property schema with the given description.
    /// </summary>
    public static OpenApiSchema String(string description)
    {
        return new OpenApiSchema { Type = JsonSchemaType.String, Description = description };
    }

    /// <summary>
    /// Creates a string property schema restricted to the given values.
    /// </summary>
    public static OpenApiSchema Enum(string description, params string[] values)
    {
        return new OpenApiSchema
        {
            Type = JsonSchemaType.String,
            Description = description,
            Enum = values.Select(value => (JsonNode)JsonValue.Create(value)).ToList(),
        };
    }
}
