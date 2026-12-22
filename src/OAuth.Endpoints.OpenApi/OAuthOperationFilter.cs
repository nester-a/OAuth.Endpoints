using Microsoft.AspNetCore.Routing;
using Microsoft.OpenApi;
using OAuth.Endpoints.Authentication;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace OAuth.Endpoints.OpenApi;

/// <summary>
/// A Swashbuckle <see cref="IOperationFilter"/> that describes the endpoints mapped by
/// <see cref="OAuthEndpointRouteBuilder"/>: form-urlencoded request bodies, RFC 6749/7662/7009
/// response schemas, and the <c>OAuthBasic</c> security requirement. Register it with
/// <see cref="OAuthEndpointsSwaggerGenExtensions.AddOAuthEndpoints"/>.
/// </summary>
public sealed class OAuthOperationFilter : IOperationFilter
{
    /// <inheritdoc />
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var endpointName = context.ApiDescription.ActionDescriptor?.EndpointMetadata?
            .OfType<EndpointNameMetadata>()
            .FirstOrDefault()?
            .EndpointName;

        switch (endpointName)
        {
            case OAuthEndpointMetadata.Token:
                DescribeToken(operation, context);
                break;
            case OAuthEndpointMetadata.AuthorizeGet:
                DescribeAuthorizeGet(operation);
                break;
            case OAuthEndpointMetadata.AuthorizePost:
                DescribeAuthorizePost(operation);
                break;
            case OAuthEndpointMetadata.Introspect:
                DescribeIntrospect(operation, context);
                break;
            case OAuthEndpointMetadata.Revoke:
                DescribeRevoke(operation, context);
                break;
            case OAuthEndpointMetadata.Metadata:
                DescribeMetadata(operation);
                break;
        }
    }

    private static void DescribeToken(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.OperationId = OAuthEndpointMetadata.Token;
        operation.Summary = "Token endpoint (RFC 6749, Section 3.2).";

        operation.RequestBody = OAuthOpenApiSchemas.FormBody(
            new Dictionary<string, IOpenApiSchema>
            {
                ["grant_type"] = OAuthOpenApiSchemas.Enum(
                    "The authorization grant type.",
                    "client_credentials",
                    "password",
                    "refresh_token",
                    "authorization_code"),
                ["username"] = OAuthOpenApiSchemas.String(
                    "The resource owner username (password grant)."),
                ["password"] = OAuthOpenApiSchemas.String(
                    "The resource owner password (password grant)."),
                ["refresh_token"] = OAuthOpenApiSchemas.String(
                    "The refresh token (refresh_token grant)."),
                ["code"] = OAuthOpenApiSchemas.String(
                    "The authorization code (authorization_code grant)."),
                ["redirect_uri"] = OAuthOpenApiSchemas.String(
                    "The redirect URI of the authorization request (authorization_code grant)."),
                ["resource"] = OAuthOpenApiSchemas.String(
                    "The target resource for which the token is requested (RFC 8707)."),
                ["scope"] = OAuthOpenApiSchemas.String(
                    "The requested scope, when scopes are supported."),
            },
            ["grant_type"],
            "A token request encoded as application/x-www-form-urlencoded.");

        JsonResponse(operation, "200", OAuthOpenApiSchemas.TokenResponse, "The requested token was issued.");
        JsonResponse(operation, "400", OAuthOpenApiSchemas.OAuthError, "The token request was rejected.");
        Unauthorized(operation);
        Security(operation, context);
    }

    private static void DescribeAuthorizeGet(OpenApiOperation operation)
    {
        operation.OperationId = OAuthEndpointMetadata.AuthorizeGet;
        operation.Summary = "Authorization endpoint (RFC 6749, Section 3.1) — renders the login page.";

        operation.Parameters =
        [
            QueryParameter("response_type", "The authorization response type; the value is code.", required: true),
            QueryParameter("client_id", "The client identifier.", required: true),
            QueryParameter("redirect_uri", "The registered redirect URI the authorization code is sent to.", required: true),
            QueryParameter("state", "An opaque value echoed back to the client."),
            QueryParameter("code_challenge", "The PKCE code challenge (RFC 7636), when PKCE is enabled."),
            QueryParameter("code_challenge_method", "The PKCE code challenge method, when PKCE is enabled."),
            QueryParameter("resource", "The requested resource (RFC 8707), when resource indicators are enabled."),
            QueryParameter("error", "The OAuth error code, on redirects caused by a rejected request."),
            QueryParameter("error_description", "A human-readable error description, on error redirects."),
        ];

        HtmlResponse(operation, "200", "The login page.");
        RedirectResponse(operation);
        HtmlResponse(operation, "400", "The authorization request is invalid and no redirect is possible.");
    }

    private static void DescribeAuthorizePost(OpenApiOperation operation)
    {
        operation.OperationId = OAuthEndpointMetadata.AuthorizePost;
        operation.Summary = "Authorization endpoint (RFC 6749, Section 3.1) — submits the login form.";

        operation.RequestBody = OAuthOpenApiSchemas.FormBody(
            new Dictionary<string, IOpenApiSchema>
            {
                ["client_id"] = OAuthOpenApiSchemas.String("The client identifier."),
                ["redirect_uri"] = OAuthOpenApiSchemas.String("The registered redirect URI."),
                ["response_type"] = OAuthOpenApiSchemas.String("The authorization response type; the value is code."),
                ["username"] = OAuthOpenApiSchemas.String("The resource owner username."),
                ["password"] = OAuthOpenApiSchemas.String("The resource owner password."),
                ["state"] = OAuthOpenApiSchemas.String("An opaque value echoed back to the client."),
                ["cancel"] = OAuthOpenApiSchemas.String("Present when the user denies the authorization request."),
                ["code_challenge"] = OAuthOpenApiSchemas.String("The PKCE code challenge (RFC 7636), when PKCE is enabled."),
                ["code_challenge_method"] = OAuthOpenApiSchemas.String("The PKCE code challenge method, when PKCE is enabled."),
                ["resource"] = OAuthOpenApiSchemas.String("The requested resource (RFC 8707), when resource indicators are enabled."),
            },
            ["client_id", "redirect_uri", "response_type", "username", "password"],
            "The login form encoded as application/x-www-form-urlencoded.");

        HtmlResponse(operation, "200", "The login page, re-rendered when the credentials are invalid.");
        RedirectResponse(operation);
        HtmlResponse(operation, "400", "The authorization request is invalid and no redirect is possible.");
    }

    private static void DescribeIntrospect(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.OperationId = OAuthEndpointMetadata.Introspect;
        operation.Summary = "Token introspection endpoint (RFC 7662).";

        operation.RequestBody = OAuthOpenApiSchemas.FormBody(
            new Dictionary<string, IOpenApiSchema>
            {
                ["token"] = OAuthOpenApiSchemas.String("The token to introspect."),
                ["token_type_hint"] = OAuthOpenApiSchemas.Enum(
                    "A hint about the token type.",
                    "access_token",
                    "refresh_token"),
            },
            ["token"],
            "An introspection request encoded as application/x-www-form-urlencoded.");

        JsonResponse(operation, "200", OAuthOpenApiSchemas.IntrospectionResponse,
            "The token state. Inactive or unknown tokens return {\"active\": false}.");
        JsonResponse(operation, "400", OAuthOpenApiSchemas.OAuthError, "The introspection request was rejected.");
        Unauthorized(operation);
        Security(operation, context);
    }

    private static void DescribeRevoke(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.OperationId = OAuthEndpointMetadata.Revoke;
        operation.Summary = "Token revocation endpoint (RFC 7009).";

        operation.RequestBody = OAuthOpenApiSchemas.FormBody(
            new Dictionary<string, IOpenApiSchema>
            {
                ["token"] = OAuthOpenApiSchemas.String("The token to revoke."),
                ["token_type_hint"] = OAuthOpenApiSchemas.Enum(
                    "A hint about the token type.",
                    "access_token",
                    "refresh_token"),
            },
            ["token"],
            "A revocation request encoded as application/x-www-form-urlencoded.");

        operation.Responses ??= new OpenApiResponses();
        operation.Responses["200"] = new OpenApiResponse
        {
            Description = "The token was revoked, or was already invalid. The response body is empty.",
        };
        JsonResponse(operation, "400", OAuthOpenApiSchemas.OAuthError, "The revocation request was rejected.");
        Unauthorized(operation);
        Security(operation, context);
    }

    private static void DescribeMetadata(OpenApiOperation operation)
    {
        operation.OperationId = OAuthEndpointMetadata.Metadata;
        operation.Summary = "Authorization server metadata (RFC 8414).";

        JsonResponse(operation, "200", OAuthOpenApiSchemas.MetadataResponse,
            "The authorization server metadata document.");
    }

    private static OpenApiParameter QueryParameter(string name, string description, bool required = false)
    {
        return new OpenApiParameter
        {
            Name = name,
            In = ParameterLocation.Query,
            Description = description,
            Required = required,
            Schema = new OpenApiSchema { Type = JsonSchemaType.String },
        };
    }

    private static void JsonResponse(
        OpenApiOperation operation,
        string statusCode,
        OpenApiSchema schema,
        string description)
    {
        operation.Responses ??= new OpenApiResponses();
        operation.Responses[statusCode] = new OpenApiResponse
        {
            Description = description,
            Content = new Dictionary<string, IOpenApiMediaType>
            {
                ["application/json"] = new OpenApiMediaType { Schema = schema },
            },
        };
    }

    private static void HtmlResponse(OpenApiOperation operation, string statusCode, string description)
    {
        operation.Responses ??= new OpenApiResponses();
        operation.Responses[statusCode] = new OpenApiResponse
        {
            Description = description,
            Content = new Dictionary<string, IOpenApiMediaType>
            {
                ["text/html"] = new OpenApiMediaType { Schema = new OpenApiSchema { Type = JsonSchemaType.String } },
            },
        };
    }

    private static void RedirectResponse(OpenApiOperation operation)
    {
        operation.Responses ??= new OpenApiResponses();
        operation.Responses["302"] = new OpenApiResponse
        {
            Description = "Redirect to the registered redirect URI with code, state, and iss " +
                "(or error parameters on a rejected request).",
            Headers = new Dictionary<string, IOpenApiHeader>
            {
                ["Location"] = new OpenApiHeader
                {
                    Description = "The redirect URI.",
                    Schema = new OpenApiSchema { Type = JsonSchemaType.String },
                },
            },
        };
    }

    private static void Unauthorized(OpenApiOperation operation)
    {
        JsonResponse(operation, "401", OAuthOpenApiSchemas.OAuthError,
            "Client authentication failed (invalid_client).");
        operation.Responses ??= new OpenApiResponses();
        var response = (OpenApiResponse)operation.Responses["401"];
        response.Headers = new Dictionary<string, IOpenApiHeader>
        {
            ["WWW-Authenticate"] = new OpenApiHeader
            {
                Description = "Basic realm=\"oauth\"",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            },
        };
    }

    private static void Security(OpenApiOperation operation, OperationFilterContext context)
    {
        // The scheme must be registered on the document before the reference is created;
        // otherwise the reference cannot resolve its target and serializes an empty name.
        OAuthOpenApiSecurity.EnsureScheme(context.Document);

        operation.Security =
        [
            new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(
                    OAuthBasicAuthentication.SchemeName,
                    context.Document,
                    null)] = [],
            },
        ];
    }
}
