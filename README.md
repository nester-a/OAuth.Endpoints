# OAuth.Endpoints

A small **.NET 10** library for building an OAuth 2.0 authorization server on ASP.NET Core minimal APIs.

The library handles client authentication, the interactive authorization endpoint, grant-type routing, form binding, OAuth error responses, and token response serialization. Your host provides client lookup, user validation, token creation, and refresh-token storage.

## Supported grants

| Grant | Request parameters | Host service required |
|---|---|---|
| `client_credentials` | `grant_type=client_credentials` | `IClientPrincipalFactory`, `IAccessTokenFactory` |
| `password` | `grant_type=password`, `username`, `password` | plus `IPasswordGrantValidator` |
| `refresh_token` | `grant_type=refresh_token`, `refresh_token` | plus `IRefreshTokenGrantValidator` |
| `authorization_code` | `grant_type=authorization_code`, `code`, `redirect_uri` | plus `IClientPrincipalFactory.FindByIdAsync`, `IUserAuthenticator`; optional `IAuthorizationCodeService`/`ILoginPageRenderer` overrides |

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
- user (`password` grant and authorization-code login): `alice` / `password`
- registered redirect URI: `http://127.0.0.1:5199/callback`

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

### authorization_code

Open the authorization URL in a browser:

```text
http://127.0.0.1:5199/oauth/authorize?response_type=code&client_id=client&redirect_uri=http%3A%2F%2F127.0.0.1%3A5199%2Fcallback&state=demo
```

Sign in as `alice` / `password`. The sample redirects to `/callback`, which displays
the one-time `code` and the echoed `state`. Exchange the code at the token endpoint:

```bash
curl -i -u client:secret \
  -d grant_type=authorization_code \
  -d code="$CODE" \
  -d redirect_uri=http://127.0.0.1:5199/callback \
  http://127.0.0.1:5199/oauth/token
```

Authorization codes live for 60 seconds and are single-use. Reusing a code returns
`invalid_grant`. The login page is stateless: it posts the credentials and the
original OAuth parameters back to `/oauth/authorize` without cookies.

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
builder.Services.AddSingleton<IUserAuthenticator, MyUserAuthenticator>();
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
- `IMemoryCache`, `IHttpContextAccessor`, and `TimeProvider`;
- the token-request registry and keyed grant handlers, including `authorization_code`;
- the default in-memory `IAuthorizationCodeService` and `ILoginPageRenderer`;
- `IClientAccessor`.

The host is still responsible for registering the factories and validators listed above and for calling `UseAuthentication()` / `UseAuthorization()`. See [`samples/OAuth.Endpoints.Sample`](samples/OAuth.Endpoints.Sample) for a complete example.

### Host services

- **`IClientPrincipalFactory`** — looks up a client by id/secret and returns a `ClientPrincipal`. Populate `AllowedGrantTypes` with the grants that client may use. For `authorization_code`, also implement `FindByIdAsync(clientId, ct)` and populate `RedirectUris`.
- **`IAccessTokenFactory`** — creates an `AccessTokenResponse` for a subject identity. If it returns a non-empty `RefreshToken`, the library includes it in the response.
- **`IPasswordGrantValidator`** — validates resource-owner credentials and returns a `ClaimsPrincipal` (or `null`).
- **`IRefreshTokenGrantValidator`** — validates a refresh token for a client id and returns the subject `ClaimsPrincipal` (or `null`). Issuance, storage, rotation, and revocation are host responsibilities.
- **`IUserAuthenticator`** — validates the login form credentials used by `/oauth/authorize` and returns a `ClaimsPrincipal` (or `null`). Required only when authorization-code flow is used; if it is missing, `/oauth/authorize` returns `501`.
- **`IAuthorizationCodeService`** — issues and redeems one-time authorization codes. The default `InMemoryAuthorizationCodeService` expires codes after 60 seconds and is single-instance only. Replace it for multi-node deployments:

```csharp
builder.Services.Replace(
    ServiceDescriptor.Singleton<IAuthorizationCodeService, MyAuthorizationCodeService>());
```

- **`ILoginPageRenderer`** — renders the login page. The default is a minimal unstyled HTML form; replace it to customize the UI or redirect to a host-owned page:

```csharp
builder.Services.Replace(
    ServiceDescriptor.Singleton<ILoginPageRenderer, MyLoginPageRenderer>());
```

A custom `IAuthorizationCodeService` must enforce single use, expiry, and binding to `client_id` and `redirect_uri`; the default implementation already does.

## Localization

The login page and HTML error pages use embedded resources:

- `src/Resources/UiStrings.resx` — neutral English;
- `src/Resources/UiStrings.ru.resx` — Russian.

OAuth `error` codes are stable and never translated. `error_description` follows
`CultureInfo.CurrentUICulture`, so it is localized in both token responses and
authorization redirects.

The library reads the current UI culture; the host configures request localization:

```csharp
using System.Globalization;
using Microsoft.AspNetCore.Localization;

var supportedCultures = new[] { new CultureInfo("en"), new CultureInfo("ru") };
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("en"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures,
});
```

This enables `Accept-Language`, the `culture`/`ui-culture` query parameters, and
the culture cookie. The library does not add its own middleware. To add another
language, add `UiStrings.<culture>.resx` next to the existing resource files.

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
| Invalid password, refresh token, or authorization code | `400` | `invalid_grant` |

`/oauth/authorize` also returns OAuth errors. If the client or redirect URI is
invalid, it responds with `400` and does not redirect. For other errors it
redirects to the validated `redirect_uri` with `error` and the original `state`:

| Situation | `error` |
|---|---|
| `response_type` is not `code` | `unsupported_response_type` |
| Client may not use `authorization_code` | `unauthorized_client` |
| User pressed Cancel | `access_denied` |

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
- No `scope` handling and no consent screen.
- No PKCE support.
- Password grant is legacy/deprecated in OAuth 2.1; it is provided for compatibility and demos.
- Refresh-token persistence, rotation, and revocation are not part of the library.
- The default `IAuthorizationCodeService` is in-memory and single-instance. Use a distributed store for multi-node deployments.
- Authorization codes expire after 60 seconds and are single-use.
- The login page is a minimal built-in HTML form; replace `ILoginPageRenderer` to customize it.
- The token and authorization endpoint paths and policy/scheme names are currently fixed (`/oauth/token`, `/oauth/authorize`, `AllowGrantType`, `OAuthBasic`).

## Security notes

The sample host uses hard-coded demo credentials and a fixed signing key. Do not reuse them in production.

For a real deployment:

- run behind HTTPS;
- use a persistent, protected refresh-token store and a distributed authorization-code store;
- validate clients and users against real credentials;
- register exact redirect URIs and keep them in sync with `ClientPrincipal.RedirectUris`;
- decide refresh-token rotation/revocation policy in the host;
- consider adding rate limiting and brute-force protection to the login page;
- avoid logging tokens, authorization codes, or client secrets.

## License

MIT. See [LICENSE](LICENSE).
