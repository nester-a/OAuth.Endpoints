namespace OAuth.Endpoints.Http;

public abstract class TokenRequest
{
    public string GrantType { get; set; } = string.Empty;
}

public class ClientCredentialsRequest : TokenRequest
{
    
}
