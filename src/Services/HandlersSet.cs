using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using OAuth.Endpoints.Common;

namespace OAuth.Endpoints.Services;

public class HandlersSet
{
    private readonly IServiceProvider provider;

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
