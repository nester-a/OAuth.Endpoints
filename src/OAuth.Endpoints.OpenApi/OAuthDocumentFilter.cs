using Microsoft.OpenApi;
using OAuth.Endpoints.Authentication;
using OAuth.Endpoints.OpenApi.Resources;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace OAuth.Endpoints.OpenApi;

/// <summary>
/// A Swashbuckle <see cref="IDocumentFilter"/> that registers the <c>OAuthBasic</c> HTTP Basic
/// security scheme, documents the <c>OAuth</c> tag, and removes root tags that no operation
/// uses. Register it with <see cref="OAuthEndpointsSwaggerGenExtensions.AddOAuthEndpoints"/>.
/// </summary>
public sealed class OAuthDocumentFilter : IDocumentFilter
{
    /// <inheritdoc />
    public void Apply(OpenApiDocument document, DocumentFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);

        document.Paths ??= new OpenApiPaths();
        document.Tags ??= new HashSet<OpenApiTag>();

        OAuthOpenApiSecurity.EnsureScheme(document);

        var usedTags = document.Paths.Values
            .SelectMany(path => path.Operations?.Values ?? Enumerable.Empty<OpenApiOperation>())
            .SelectMany(operation => operation.Tags ?? Enumerable.Empty<OpenApiTagReference>())
            .Select(tag => tag.Name)
            .Where(name => name is not null)
            .ToHashSet(StringComparer.Ordinal);

        var unused = document.Tags.Where(tag => !usedTags.Contains(tag.Name)).ToList();
        foreach (var tag in unused)
        {
            document.Tags.Remove(tag);
        }

        if (usedTags.Contains(OAuthEndpointMetadata.Tag))
        {
            var oauthTag = document.Tags.FirstOrDefault(tag =>
                string.Equals(tag.Name, OAuthEndpointMetadata.Tag, StringComparison.Ordinal));
            if (oauthTag is null)
            {
                document.Tags.Add(new OpenApiTag
                {
                    Name = OAuthEndpointMetadata.Tag,
                    Description = OpenApiStrings.OAuthTagDescription,
                });
            }
            else if (string.IsNullOrEmpty(oauthTag.Description))
            {
                oauthTag.Description = OpenApiStrings.OAuthTagDescription;
            }
        }
    }
}
