using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OAuth.Endpoints.Common;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Services;

public static class TokenRequestHandlerServiceCollectionExtensions
{
    public static IServiceCollection AddTokenRequestGrant<TRequest, THandler>(
        this IServiceCollection services,
        string grantType,
        Func<IFormCollection, TRequest?> binder)
        where TRequest : TokenRequest
        where THandler : class, ITokenRequestHandler
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(grantType);
        ArgumentNullException.ThrowIfNull(binder);

        services.AddSingleton(new TokenRequestGrantRegistration(grantType, form => binder(form)));
        services.AddTokenRequestHandler<THandler>(grantType);
        return services;
    }

    public static IServiceCollection AddTokenRequestHandler<THandler>(this IServiceCollection services, string grantType)
        where THandler : class, ITokenRequestHandler
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(grantType);

        services.AddKeyedTransient<ITokenRequestHandler, THandler>(KeyPrefixes.Handlers + grantType);
        return services;
    }
}
