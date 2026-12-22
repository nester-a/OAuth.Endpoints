using Microsoft.AspNetCore.Http;

namespace OAuth.Endpoints.Security;

/// <summary>
/// Default <see cref="IClientAccessor"/> that reads the client from the current HTTP context user.
/// </summary>
public class DefaultClientAccessor : IClientAccessor
{
    private readonly IHttpContextAccessor httpContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultClientAccessor"/> class.
    /// </summary>
    /// <param name="httpContext">Accessor for the current HTTP context.</param>
    public DefaultClientAccessor(IHttpContextAccessor httpContext)
    {
        this.httpContext = httpContext;
    }

    /// <inheritdoc />
    public ClientPrincipal? Client => httpContext.HttpContext?.User as ClientPrincipal;
}
