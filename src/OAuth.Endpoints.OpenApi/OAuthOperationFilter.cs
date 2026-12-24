using Microsoft.AspNetCore.Routing;
using Microsoft.OpenApi;
using OAuth.Endpoints.Authentication;
using OAuth.Endpoints.OpenApi.Resources;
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
        operation.Summary = OpenApiStrings.TokenSummary;

        operation.RequestBody = OAuthOpenApiSchemas.FormBody(
            new Dictionary<string, IOpenApiSchema>
            {
                ["grant_type"] = OAuthOpenApiSchemas.Enum(
                    OpenApiStrings.GrantTypeDescription,
                    "client_credentials",
                    "password",
                    "refresh_token",
                    "authorization_code"),
                ["username"] = OAuthOpenApiSchemas.String(
                    OpenApiStrings.UsernamePasswordGrantDescription),
                ["password"] = OAuthOpenApiSchemas.String(
                    OpenApiStrings.PasswordDescription),
                ["refresh_token"] = OAuthOpenApiSchemas.String(
                    OpenApiStrings.RefreshTokenDescription),
                ["code"] = OAuthOpenApiSchemas.String(
                    OpenApiStrings.CodeDescription),
                ["redirect_uri"] = OAuthOpenApiSchemas.String(
                    OpenApiStrings.RedirectUriTokenDescription),
                ["resource"] = OAuthOpenApiSchemas.String(
                    OpenApiStrings.ResourceTokenDescription),
                ["scope"] = OAuthOpenApiSchemas.String(
                    OpenApiStrings.ScopeRequestDescription),
            },
            ["grant_type"],
            OpenApiStrings.TokenRequestBodyDescription);

        JsonResponse(operation, "200", OAuthOpenApiSchemas.CreateTokenResponse(),
            OpenApiStrings.TokenIssuedResponseDescription);
        JsonResponse(operation, "400", OAuthOpenApiSchemas.CreateOAuthError(),
            OpenApiStrings.TokenRejectedResponseDescription);
        Unauthorized(operation);
        Security(operation, context);
    }

    private static void DescribeAuthorizeGet(OpenApiOperation operation)
    {
        operation.OperationId = OAuthEndpointMetadata.AuthorizeGet;
        operation.Summary = OpenApiStrings.AuthorizeGetSummary;

        operation.Parameters =
        [
            QueryParameter("response_type", OpenApiStrings.ResponseTypeDescription, required: true),
            QueryParameter("client_id", OpenApiStrings.ClientIdDescription, required: true),
            QueryParameter("redirect_uri", OpenApiStrings.RedirectUriAuthorizeDescription, required: true),
            QueryParameter("state", OpenApiStrings.StateDescription),
            QueryParameter("code_challenge", OpenApiStrings.CodeChallengeDescription),
            QueryParameter("code_challenge_method", OpenApiStrings.CodeChallengeMethodDescription),
            QueryParameter("resource", OpenApiStrings.RequestedResourceDescription),
            QueryParameter("error", OpenApiStrings.ErrorQueryDescription),
            QueryParameter("error_description", OpenApiStrings.ErrorDescriptionQueryDescription),
        ];

        HtmlResponse(operation, "200", OpenApiStrings.LoginPageResponseDescription);
        RedirectResponse(operation);
        HtmlResponse(operation, "400", OpenApiStrings.InvalidAuthorizationResponseDescription);
    }

    private static void DescribeAuthorizePost(OpenApiOperation operation)
    {
        operation.OperationId = OAuthEndpointMetadata.AuthorizePost;
        operation.Summary = OpenApiStrings.AuthorizePostSummary;

        operation.RequestBody = OAuthOpenApiSchemas.FormBody(
            new Dictionary<string, IOpenApiSchema>
            {
                ["client_id"] = OAuthOpenApiSchemas.String(OpenApiStrings.ClientIdDescription),
                ["redirect_uri"] = OAuthOpenApiSchemas.String(OpenApiStrings.RedirectUriDescription),
                ["response_type"] = OAuthOpenApiSchemas.String(OpenApiStrings.ResponseTypeDescription),
                ["username"] = OAuthOpenApiSchemas.String(OpenApiStrings.UsernameDescription),
                ["password"] = OAuthOpenApiSchemas.String(OpenApiStrings.PasswordFormDescription),
                ["state"] = OAuthOpenApiSchemas.String(OpenApiStrings.StateDescription),
                ["cancel"] = OAuthOpenApiSchemas.String(OpenApiStrings.CancelDescription),
                ["code_challenge"] = OAuthOpenApiSchemas.String(OpenApiStrings.CodeChallengeDescription),
                ["code_challenge_method"] = OAuthOpenApiSchemas.String(OpenApiStrings.CodeChallengeMethodDescription),
                ["resource"] = OAuthOpenApiSchemas.String(OpenApiStrings.RequestedResourceDescription),
            },
            ["client_id", "redirect_uri", "response_type", "username", "password"],
            OpenApiStrings.AuthorizePostRequestBodyDescription);

        HtmlResponse(operation, "200", OpenApiStrings.LoginPageInvalidCredentialsResponseDescription);
        RedirectResponse(operation);
        HtmlResponse(operation, "400", OpenApiStrings.InvalidAuthorizationResponseDescription);
    }

    private static void DescribeIntrospect(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.OperationId = OAuthEndpointMetadata.Introspect;
        operation.Summary = OpenApiStrings.IntrospectSummary;

        operation.RequestBody = OAuthOpenApiSchemas.FormBody(
            new Dictionary<string, IOpenApiSchema>
            {
                ["token"] = OAuthOpenApiSchemas.String(OpenApiStrings.TokenIntrospectDescription),
                ["token_type_hint"] = OAuthOpenApiSchemas.Enum(
                    OpenApiStrings.TokenTypeHintDescription,
                    "access_token",
                    "refresh_token"),
            },
            ["token"],
            OpenApiStrings.IntrospectRequestBodyDescription);

        JsonResponse(operation, "200", OAuthOpenApiSchemas.CreateIntrospectionResponse(),
            OpenApiStrings.IntrospectSuccessResponseDescription);
        JsonResponse(operation, "400", OAuthOpenApiSchemas.CreateOAuthError(),
            OpenApiStrings.IntrospectRejectedResponseDescription);
        Unauthorized(operation);
        Security(operation, context);
    }

    private static void DescribeRevoke(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.OperationId = OAuthEndpointMetadata.Revoke;
        operation.Summary = OpenApiStrings.RevokeSummary;

        operation.RequestBody = OAuthOpenApiSchemas.FormBody(
            new Dictionary<string, IOpenApiSchema>
            {
                ["token"] = OAuthOpenApiSchemas.String(OpenApiStrings.TokenRevokeDescription),
                ["token_type_hint"] = OAuthOpenApiSchemas.Enum(
                    OpenApiStrings.TokenTypeHintDescription,
                    "access_token",
                    "refresh_token"),
            },
            ["token"],
            OpenApiStrings.RevokeRequestBodyDescription);

        operation.Responses ??= new OpenApiResponses();
        operation.Responses["200"] = new OpenApiResponse
        {
            Description = OpenApiStrings.RevokeSuccessResponseDescription,
        };
        JsonResponse(operation, "400", OAuthOpenApiSchemas.CreateOAuthError(),
            OpenApiStrings.RevokeRejectedResponseDescription);
        Unauthorized(operation);
        Security(operation, context);
    }

    private static void DescribeMetadata(OpenApiOperation operation)
    {
        operation.OperationId = OAuthEndpointMetadata.Metadata;
        operation.Summary = OpenApiStrings.MetadataSummary;

        JsonResponse(operation, "200", OAuthOpenApiSchemas.CreateMetadataResponse(),
            OpenApiStrings.MetadataResponseDescription);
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
            Description = OpenApiStrings.RedirectResponseDescription,
            Headers = new Dictionary<string, IOpenApiHeader>
            {
                ["Location"] = new OpenApiHeader
                {
                    Description = OpenApiStrings.LocationHeaderDescription,
                    Schema = new OpenApiSchema { Type = JsonSchemaType.String },
                },
            },
        };
    }

    private static void Unauthorized(OpenApiOperation operation)
    {
        JsonResponse(operation, "401", OAuthOpenApiSchemas.CreateOAuthError(),
            OpenApiStrings.ClientAuthenticationFailedResponseDescription);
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
