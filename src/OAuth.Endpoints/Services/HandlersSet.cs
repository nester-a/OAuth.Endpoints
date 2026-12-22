using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using OAuth.Endpoints.Common;

namespace OAuth.Endpoints.Services;

/// <summary>
/// Resolves keyed token-request handlers registered for grant types.
/// </summary>
public class HandlersSet
{
    private readonly IServiceProvider provider;

    /// <summary>
    /// Initializes a new instance of the <see cref="HandlersSet"/> class.
    /// </summary>
    /// <param name="provider">The service provider used to resolve keyed handlers.</param>
    public HandlersSet(IServiceProvider provider)
    {
        this.provider = provider;
    }

    internal bool TryGetHandler(string key, [NotNullWhen(true)] out ITokenRequestHandler? handler)
    {
        handler = provider.GetKeyedService<ITokenRequestHandler>(KeyPrefixes.Handlers + key);

        return handler is not null;
    }
}
