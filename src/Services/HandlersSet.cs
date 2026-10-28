using System.Diagnostics.CodeAnalysis;
using OAuth.Endpoints.Abstraction;
using OAuth.Endpoints.Common;

namespace OAuth.Endpoints.Services;

public class HandlersSet
{
    private readonly IKeyedServiceProvider provider;

    public HandlersSet(IKeyedServiceProvider provider)
    {
        this.provider = provider;
    }

    internal bool TryGetHandler(string key, [NotNullWhen(true)] out ITokenRequestHandler? handler)
    {
        handler = provider.GetKeyedService<ITokenRequestHandler>(KeyPrefixes.Handlers + key);

        return handler is not null;
    }
}