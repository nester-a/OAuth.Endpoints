using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;

namespace OAuth.Endpoints.Http;

public sealed class TokenRequestRegistry
{
    private readonly ConcurrentDictionary<string, Func<IFormCollection, TokenRequest?>> binders = new(StringComparer.Ordinal);

    public void Register(string grantType, Func<IFormCollection, TokenRequest?> binder)
    {
        RegisterCore(grantType, binder);
    }

    public void Register<TRequest>(string grantType, Func<IFormCollection, TRequest?> binder)
        where TRequest : TokenRequest
    {
        RegisterCore(grantType, form => binder(form));
    }

    private void RegisterCore(string grantType, Func<IFormCollection, TokenRequest?> binder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(grantType);
        ArgumentNullException.ThrowIfNull(binder);

        binders[grantType] = form =>
        {
            var request = binder(form);
            if (request is not null)
            {
                request.GrantType = grantType;
            }

            return request;
        };
    }

    public bool TryCreate(string grantType, IFormCollection form, [NotNullWhen(true)] out TokenRequest? request)
    {
        request = null;

        if (!binders.TryGetValue(grantType, out var binder))
        {
            return false;
        }

        request = binder(form);
        return request is not null;
    }
}
