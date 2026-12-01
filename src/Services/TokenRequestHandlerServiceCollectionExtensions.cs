using Microsoft.Extensions.DependencyInjection;
using OAuth.Endpoints.Common;

namespace OAuth.Endpoints.Services;

public static class TokenRequestHandlerServiceCollectionExtensions
{
    public static IServiceCollection AddTokenRequestHandler<THandler>(this IServiceCollection services, string grantType)
        where THandler : class, ITokenRequestHandler
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(grantType);

        services.AddKeyedTransient<ITokenRequestHandler, THandler>(KeyPrefixes.Handlers + grantType);
        return services;
    }
}
