using Microsoft.AspNetCore.Authorization;

namespace OAuth.Endpoints.Authorization
{
    /// <summary>
    /// Authorization requirement that allows a token request when the authenticated client
    /// is permitted to use the requested <c>grant_type</c>.
    /// </summary>
    public class AllowGrantTypeRequirement : IAuthorizationRequirement
    {
        /// <summary>
        /// The name of the authorization policy that uses this requirement.
        /// </summary>
        public const string PolicyName = "AllowGrantType";
    }
}
