using System.Diagnostics.CodeAnalysis;
using OAuth.Endpoints.Abstraction;
using OAuth.Endpoints.Common;

namespace OAuth.Endpoints.Services;

internal class HandlersSet
{
    private readonly IKeyedServiceProvider provider;

    internal HandlersSet(IKeyedServiceProvider provider)
    {
        this.provider = provider;
    }

    internal bool TryGetHandler(string key, [NotNullWhen(true)] out IGrantTypeHandler? handler)
    {
        handler = provider.GetKeyedService<IGrantTypeHandler>(KeyPrefixes.Handlers + key);

        return handler is not null;
    }
}