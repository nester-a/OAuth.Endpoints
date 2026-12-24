using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using OAuth.Endpoints.OpenApi.Resources;

namespace OAuth.Endpoints.OpenApi;

/// <summary>
/// Reusable OpenAPI schemas for the OAuth endpoint responses.
/// </summary>
internal static class OAuthOpenApiSchemas
{
    /// <summary>
    /// Creates the schema of a token endpoint success response (RFC 6749, Section 5.1).
    /// </summary>
    /// <returns>The token response schema.</returns>
    public static OpenApiSchema CreateTokenResponse()
    {
        return new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Required = new HashSet<string> { "access_token", "token_type", "expires_in" },
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["access_token"] = String(OpenApiStrings.AccessTokenDescription),
                ["token_type"] = String(OpenApiStrings.TokenTypeIssuedDescription),
                ["expires_in"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.Integer,
                    Description = OpenApiStrings.ExpiresInDescription,
                },
                ["refresh_token"] = String(OpenApiStrings.RefreshTokenSchemaDescription),
                ["scope"] = String(OpenApiStrings.ScopeTokenSchemaDescription),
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
    }

    /// <summary>
    /// Creates the schema of an OAuth error response (RFC 6749, Section 5.2).
    /// </summary>
    /// <returns>The OAuth error response schema.</returns>
    public static OpenApiSchema CreateOAuthError()
    {
        return new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Required = new HashSet<string> { "error" },
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["error"] = String(OpenApiStrings.ErrorCodeDescription),
                ["error_description"] = String(OpenApiStrings.ErrorDescriptionSchemaDescription),
                ["error_uri"] = String(OpenApiStrings.ErrorUriDescription),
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
    }

    /// <summary>
    /// Creates the schema of a token introspection response (RFC 7662, Section 2.2).
    /// </summary>
    /// <returns>The introspection response schema.</returns>
    public static OpenApiSchema CreateIntrospectionResponse()
    {
        return new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Required = new HashSet<string> { "active" },
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["active"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.Boolean,
                    Description = OpenApiStrings.ActiveDescription,
                },
                ["scope"] = String(OpenApiStrings.ScopeIntrospectionDescription),
                ["client_id"] = String(OpenApiStrings.ClientIdSchemaDescription),
                ["username"] = String(OpenApiStrings.UsernameSchemaDescription),
                ["token_type"] = String(OpenApiStrings.TokenTypeIntrospectionDescription),
                ["exp"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.Integer,
                    Description = OpenApiStrings.ExpDescription,
                },
                ["iat"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.Integer,
                    Description = OpenApiStrings.IatDescription,
                },
                ["nbf"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.Integer,
                    Description = OpenApiStrings.NbfDescription,
                },
                ["sub"] = String(OpenApiStrings.SubDescription),
                ["aud"] = String(OpenApiStrings.AudDescription),
                ["iss"] = String(OpenApiStrings.IssDescription),
                ["jti"] = String(OpenApiStrings.JtiDescription),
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
    }

    /// <summary>
    /// Creates the schema of an authorization server metadata document (RFC 8414).
    /// </summary>
    /// <returns>The metadata response schema.</returns>
    public static OpenApiSchema CreateMetadataResponse()
    {
        return new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["issuer"] = String(OpenApiStrings.IssuerDescription),
                ["authorization_endpoint"] = String(OpenApiStrings.AuthorizationEndpointDescription),
                ["token_endpoint"] = String(OpenApiStrings.TokenEndpointDescription),
                ["introspection_endpoint"] = String(OpenApiStrings.IntrospectionEndpointDescription),
                ["revocation_endpoint"] = String(OpenApiStrings.RevocationEndpointDescription),
                ["grant_types_supported"] = String(OpenApiStrings.GrantTypesSupportedDescription),
                ["response_types_supported"] = String(OpenApiStrings.ResponseTypesSupportedDescription),
                ["token_endpoint_auth_methods_supported"] =
                    String(OpenApiStrings.TokenEndpointAuthMethodsSupportedDescription),
                ["code_challenge_methods_supported"] =
                    String(OpenApiStrings.CodeChallengeMethodsSupportedDescription),
                ["authorization_response_iss_parameter_supported"] =
                    String(OpenApiStrings.AuthorizationResponseIssSupportedDescription),
            },
        };
    }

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
    /// <param name="description">The property description.</param>
    /// <returns>The string schema.</returns>
    public static OpenApiSchema String(string description)
    {
        return new OpenApiSchema { Type = JsonSchemaType.String, Description = description };
    }

    /// <summary>
    /// Creates a string property schema restricted to the given values.
    /// </summary>
    /// <param name="description">The property description.</param>
    /// <param name="values">The allowed values.</param>
    /// <returns>The enum schema.</returns>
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
