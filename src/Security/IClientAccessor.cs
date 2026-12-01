namespace OAuth.Endpoints.Security;

public interface IClientAccessor
{
    ClientPrincipal? Client { get; }
}
