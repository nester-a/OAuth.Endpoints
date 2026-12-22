using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;

namespace OAuth.Endpoints.Http;

/// <summary>
/// Maps grant type names to form binders that create token requests.
/// </summary>
/// <remarks>
/// Registrations are thread-safe, but they are intended to be made during application startup.
/// </remarks>
public sealed class TokenRequestRegistry
{
    private readonly ConcurrentDictionary<string, Func<IFormCollection, TokenRequest?>> binders = new(StringComparer.Ordinal);

    /// <summary>
    /// Registers a binder for a grant type.
    /// </summary>
    /// <param name="grantType">The grant type name, for example <c>client_credentials</c>.</param>
    /// <param name="binder">A function that binds the request form to a token request.</param>
    /// <exception cref="ArgumentException"><paramref name="grantType"/> is empty or white space.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="binder"/> is <see langword="null"/>.</exception>
    public void Register(string grantType, Func<IFormCollection, TokenRequest?> binder)
    {
        RegisterCore(grantType, binder);
    }

    /// <summary>
    /// Registers a strongly typed binder for a grant type.
    /// </summary>
    /// <typeparam name="TRequest">The token request type created by the binder.</typeparam>
    /// <param name="grantType">The grant type name, for example <c>password</c>.</param>
    /// <param name="binder">A function that binds the request form to a token request.</param>
    /// <exception cref="ArgumentException"><paramref name="grantType"/> is empty or white space.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="binder"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Creates a token request for the specified grant type.
    /// </summary>
    /// <param name="grantType">The grant type name.</param>
    /// <param name="form">The submitted form.</param>
    /// <param name="request">
    /// The created request when the method returns <see langword="true"/>; otherwise <see langword="null"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when a binder is registered and produced a request; otherwise <see langword="false"/>.
    /// </returns>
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
