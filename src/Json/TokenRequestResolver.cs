using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Json;

public class TokenRequestResolver : DefaultJsonTypeInfoResolver
{
    private static readonly TokenRequestResolver _instance;
    private readonly Dictionary<string, Type> derivedGrantTypes;
    private TokenRequestResolver()
    {
        derivedGrantTypes = [];
    }

    static TokenRequestResolver()
    {
        _instance = new TokenRequestResolver();
    }

    public static TokenRequestResolver Instance => _instance;

    public override JsonTypeInfo GetTypeInfo(Type type, JsonSerializerOptions options)
    {
        JsonTypeInfo typeInfo = base.GetTypeInfo(type, options);

        if (typeof(TokenRequest).IsAssignableFrom(type))
        {
            foreach (var prop in typeInfo.Properties)
            {
                prop.Name = JsonNamingPolicy.SnakeCaseLower.ConvertName(prop.Name);
            }
        }

        if (type == typeof(TokenRequest))
        {
            typeInfo.PolymorphismOptions = new JsonPolymorphismOptions
            {
                TypeDiscriminatorPropertyName = nameof(TokenRequest.GrantType)
            };
            foreach (var gt in derivedGrantTypes)
                typeInfo.PolymorphismOptions.DerivedTypes.Add(new(gt.Value, gt.Key));
        }
        return typeInfo;
    }

    public void AddDerivedGrantType<T>(string grantType) where T : TokenRequest
    {
        derivedGrantTypes[grantType] = typeof(T);
    }
}