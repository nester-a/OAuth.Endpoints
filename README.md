# OAuth.Endpoints

A small **.NET 10** library for building an OAuth 2.0 token endpoint on ASP.NET Core minimal APIs.

The library handles client authentication, grant-type routing, form binding, OAuth error responses, and token response serialization. Your host provides client lookup, user validation, token creation, and refresh-token storage.

## Supported grants

| Grant | Request parameters | Host service required |
|---|---|---|
| `client_credentials` | `grant_type=client_credentials` | `IClientPrincipalFactory`, `IAccessTokenFactory` |
| `password` | `grant_type=password`, `username`, `password` | plus `IPasswordGrantValidator` |
| `refresh_token` | `grant_type=refresh_token`, `refresh_token` | plus `IRefreshTokenGrantValidator` |

Client authentication uses `client_secret_basic`:

```text
Authorization: Basic base64(client_id + ":" + client_secret)
```

The token endpoint accepts `application/x-www-form-urlencoded` requests and responds with JSON.

## Requirements

- .NET 10 SDK
- ASP.NET Core

## Quick start

Run the sample host:

```bash
dotnet run --project samples/OAuth.Endpoints.Sample --urls http://127.0.0.1:5199
```

Demo credentials:

- client: `client` / `secret`
- password grant user: `alice` / `password`

### client_credentials

```bash
curl -i -u client:secret \
  -d grant_type=client_credentials \
  http://127.0.0.1:5199/oauth/token
```

### password

```bash
curl -i -u client:secret \
  -d grant_type=password \
  -d username=alice \
  -d password=password \
  http://127.0.0.1:5199/oauth/token
```

The response contains a `refresh_token` in the sample host.

### refresh_token

```bash
curl -i -u client:secret \
  -d grant_type=refresh_token \
  -d refresh_token="$REFRESH_TOKEN" \
  http://127.0.0.1:5199/oauth/token
```

The sample refresh tokens are one-time and bound to the client id. Reusing one returns `invalid_grant`.

## Host setup

```csharp
using OAuth.Endpoints;
using OAuth.Endpoints.Authentication;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOAuthEndpointsSupport();

builder.Services.Configure<OAuthBasicSchemeOptions>(
    OAuthBasicAuthentication.SchemeName,
    options => options.PrincipalAbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5));

builder.Services.AddSingleton<IClientPrincipalFactory, MyClientPrincipalFactory>();
builder.Services.AddScoped<IAccessTokenFactory, MyAccessTokenFactory>();
builder.Services.AddSingleton<IPasswordGrantValidator, MyPasswordGrantValidator>();
builder.Services.AddSingleton<IRefreshTokenGrantValidator, MyRefreshTokenValidator>();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.MapOAuthEndpoints();

app.Run();
```

`AddOAuthEndpointsSupport()` registers:

- the `OAuthBasic` authentication scheme as the default;
- the `AllowGrantType` authorization policy;
- `IMemoryCache` and `IHttpContextAccessor`;
- the token-request registry and keyed grant handlers;
- `IClientAccessor`.

The host is still responsible for registering the factories and validators listed above and for calling `UseAuthentication()` / `UseAuthorization()`. See [`samples/OAuth.Endpoints.Sample`](samples/OAuth.Endpoints.Sample) for a complete example.

### Host services

- **`IClientPrincipalFactory`** — looks up a client by id/secret and returns a `ClientPrincipal`. Populate `AllowedGrantTypes` with the grants that client may use.
- **`IAccessTokenFactory`** — creates an `AccessTokenResponse` for a subject identity. If it returns a non-empty `RefreshToken`, the library includes it in the response.
- **`IPasswordGrantValidator`** — validates resource-owner credentials and returns a `ClaimsPrincipal` (or `null`).
- **`IRefreshTokenGrantValidator`** — validates a refresh token for a client id and returns the subject `ClaimsPrincipal` (or `null`). Issuance, storage, rotation, and revocation are host responsibilities.

## Adding a custom grant type

Register the request binder and handler together:

```csharp
builder.Services.AddTokenRequestGrant<MyTokenRequest, MyTokenRequestHandler>(
    "my_grant",
    MyTokenRequest.Bind);
```

`MyTokenRequest` must derive from `TokenRequest` and expose a static
`Bind(IFormCollection)` returning `MyTokenRequest?`. Also add `"my_grant"` to the
client's `AllowedGrantTypes`.

## OAuth error responses

| Situation | Status | `error` |
|---|---|---|
| Missing or invalid client credentials | `401` | `invalid_client` |
| Missing `grant_type` or malformed request | `400` | `invalid_request` |
| Grant type has no registered handler | `400` | `unsupported_grant_type` |
| Client is not allowed to use the grant | `400` | `unauthorized_client` |
| Invalid password or refresh token | `400` | `invalid_grant` |

A `401` response also includes `WWW-Authenticate: Basic realm="oauth"`.

All OAuth responses include:

```text
Cache-Control: no-store
Pragma: no-cache
```

## Project layout

```text
src/OAuth.Endpoints/            library
samples/OAuth.Endpoints.Sample/ runnable demo host
tests/OAuth.Endpoints.Tests/    xUnit unit and integration tests
```

## Build and test

```bash
dotnet build OAuth.Endpoints.sln
dotnet test OAuth.Endpoints.sln
```

The test project uses xUnit and `Microsoft.AspNetCore.Mvc.Testing`. Keep that package on 10.x for this `net10.0` project; 11.x targets `net11.0`.

## Current limitations

- Only `client_secret_basic` is supported. `client_secret_post` and public clients are not implemented.
- No `scope` handling.
- Password grant is legacy/deprecated in OAuth 2.1; it is provided for compatibility and demos.
- Refresh-token persistence, rotation, and revocation are not part of the library.
- The token endpoint path and policy/scheme names are currently fixed (`/oauth/token`, `AllowGrantType`, `OAuthBasic`).

## Security notes

The sample host uses hard-coded demo credentials and a fixed signing key. Do not reuse them in production.

For a real deployment:

- run behind HTTPS;
- use a persistent, protected refresh-token store;
- validate clients and users against real credentials;
- decide refresh-token rotation/revocation policy in the host;
- avoid logging tokens or client secrets.

## License

MIT. See [LICENSE](LICENSE).
