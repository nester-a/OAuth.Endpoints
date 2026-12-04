using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OAuth.Endpoints.Common;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Services;

/// <summary>
/// Extension methods for registering token request grants and handlers.
/// </summary>
public static class TokenRequestHandlerServiceCollectionExtensions
{
    /// <summary>
    /// Registers a token request binder and a keyed handler for a custom grant type.
    /// </summary>
    /// <typeparam name="TRequest">The token request type produced by the binder.</typeparam>
    /// <typeparam name="THandler">The handler type for the grant.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="grantType">The grant type name, for example <c>my_grant</c>.</param>
    /// <param name="binder">A function that binds the request form to a token request.</param>
    /// <returns>The same service collection instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> or <paramref name="binder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="grantType"/> is empty or white space.</exception>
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

    /// <summary>
    /// Registers a keyed token request handler for a grant type without registering a binder.
    /// </summary>
    /// <typeparam name="THandler">The handler type for the grant.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="grantType">The grant type name.</param>
    /// <returns>The same service collection instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="grantType"/> is empty or white space.</exception>
    public static IServiceCollection AddTokenRequestHandler<THandler>(this IServiceCollection services, string grantType)
        where THandler : class, ITokenRequestHandler
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(grantType);

        services.AddKeyedTransient<ITokenRequestHandler, THandler>(KeyPrefixes.Handlers + grantType);
        return services;
    }
}
