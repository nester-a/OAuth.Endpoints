using System.Diagnostics.CodeAnalysis;
using OAuth.Endpoints.Abstraction;
using OAuth.Endpoints.Common;

namespace OAuth.Endpoints.Services;

internal class BindersSet
{
    private readonly IKeyedServiceProvider provider;

    internal BindersSet(IKeyedServiceProvider provider)
    {
        this.provider = provider;
    }

    internal bool TryGetBinder(string key, [NotNullWhen(true)] out IGrantTypeBinder<IGrantType>? binder)
    {
        binder = provider.GetKeyedService<IGrantTypeBinder<IGrantType>>(KeyPrefixes.Binders + key);

        return binder is not null;
    }
}