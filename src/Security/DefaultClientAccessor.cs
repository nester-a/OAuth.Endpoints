namespace OAuth.Endpoints.Security;

public class DefaultClientAccessor : IClientAccessor
{
    private readonly IHttpContextAccessor httpContext;

    public DefaultClientAccessor(IHttpContextAccessor httpContext)
    {
        this.httpContext = httpContext;
    }

    public ClientPrincipal? Client => httpContext.HttpContext?.User as ClientPrincipal;
}