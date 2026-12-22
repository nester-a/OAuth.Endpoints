using Microsoft.AspNetCore.Http;
using OAuth.Endpoints.Http;

namespace OAuth.Endpoints.Services;

internal sealed record TokenRequestGrantRegistration(
    string GrantType,
    Func<IFormCollection, TokenRequest?> Binder);
