using Microsoft.AspNetCore.Http;

namespace OAuth.Endpoints.Http;

public interface ILoginPageRenderer
{
    Task<IResult> RenderAsync(
        HttpContext context,
        AuthorizationRequest request,
        string? error);
}
