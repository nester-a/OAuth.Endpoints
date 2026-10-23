using Microsoft.AspNetCore.Authorization;

namespace OAuth.Endpoints.Authorization
{
    public class AllowGrantTypeRequirement : IAuthorizationRequirement
    {
        public const string PolicyName = "AllowGrantType";
    }
}