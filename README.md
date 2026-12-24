# OAuth.Endpoints

A small **.NET 10** library for building an OAuth 2.0 authorization server on ASP.NET Core minimal APIs.

The library handles client authentication, the interactive authorization endpoint, grant-type routing, form binding, OAuth error responses, and token response serialization. Your host provides client lookup, user validation, token creation, and refresh-token storage.

> **2.0.0:** `AddOAuthEndpointsSupport()` now returns `OAuthEndpointsServicesBuilder` instead of
> `IServiceCollection`. The change is binary-breaking, so hosts must be recompiled. It is also
> source-breaking for code that used the returned value as `IServiceCollection`: use `.Services`
> (for example, `services.AddOAuthEndpointsSupport().Services.AddSingleton(...)`) or ignore the
> return value. Use the builder to enable optional features such as RFC 8707 resource indicators.
>
> **2.1.0:** adds opt-in PKCE (RFC 7636), the RFC 9207 `iss` authorization response parameter, and
> RFC 8414 authorization server metadata. All three are opt-in, so existing hosts keep their
> behavior until they enable them.
>
> **2.2.0:** empty `resource` form values are ignored; resource indicators can be required or
> rejected per grant type; all endpoints carry OpenAPI metadata (tag, operation ids, status
> codes, the `OAuthBasic` security scheme); a companion `OAuth.Endpoints.OpenApi` package adds
> full Swashbuckle descriptions; `AddOAuthEndpointsLocalization()` registers the `en`/`ru`
> cultures for the UI resources.

Optional token introspection (RFC 7662) and revocation (RFC 7009) endpoints can be mapped explicitly:

```csharp
app.MapOAuthEndpoints()
   .MapIntrospect()
   .MapRevoke();
```

The host supplies `ITokenIntrospectionService` and `ITokenRevocationService` implementations.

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

PKCE (RFC 7636) is available as an opt-in for the authorization-code flow; see
[PKCE](#pkce-rfc-7636).

## Resource indicators (RFC 8707)

Resource indicators are opt-in. Enable them through the builder returned by
`AddOAuthEndpointsSupport()`:

```csharp
builder.Services.AddOAuthEndpointsSupport()
    .WithResourceIndicators();
```

When enabled, the token endpoint accepts the `resource` parameter for every grant type,
and `/oauth/authorize` accepts it for the authorization-code flow. Values must be absolute
URIs without a fragment; duplicates are removed and multiple values are allowed by default.
Invalid values produce `400 invalid_target` (or a redirect with `invalid_target` from the
authorization endpoint).

The library validates the syntax by default. Register an `IResourceIndicatorValidator` to
apply a client-specific allowlist:

```csharp
builder.Services.AddSingleton<IResourceIndicatorValidator, MyResourceValidator>();
```

To restrict the issued token to the requested resources, implement
`IResourceAwareAccessTokenFactory` in addition to `IAccessTokenFactory`. It is called only
when the request contains at least one resource:

```csharp
public sealed class MyAccessTokenFactory : IAccessTokenFactory, IResourceAwareAccessTokenFactory
{
    public Task<AccessTokenResponse> CreateTokenAsync(
        ClaimsIdentity owner,
        CancellationToken cancellationToken = default)
        => CreateTokenAsync(owner, [], cancellationToken);

    public Task<AccessTokenResponse> CreateTokenAsync(
        ClaimsIdentity owner,
        IReadOnlyList<string> resources,
        CancellationToken cancellationToken = default)
    {
        // Use "resources" as the JWT "aud" value, or fall back to the default audience.
    }
}
```

`resource` is rejected for `refresh_token` by default because the library does not store
refresh tokens and cannot verify the originally granted resources. Set
`ResourceIndicatorOptions.RejectUnverifiedRefreshResources` to `false` only if the host
accounts for that risk. `ResourceIndicatorOptions` also exposes `AllowMultiple` and
`RequireResource`.

Empty and whitespace-only `resource` values are ignored: clients that always send optional
form fields (Swagger UI, many HTTP clients) send `resource=`, and such values are not
treated as resource indicators.

Resource handling can be tuned per grant type:

```csharp
builder.Services.Configure<ResourceIndicatorOptions>(options =>
{
    // client_credentials must present exactly one resource
    options.RequireResourceGrantTypes.Add("client_credentials");
    options.AllowMultiple = false;

    // password, refresh_token, and authorization_code do not support resource at all;
    // a non-empty resource is rejected with invalid_request, empty values are ignored
    options.RejectResourceGrantTypes.Add("password");
    options.RejectResourceGrantTypes.Add("refresh_token");
    options.RejectResourceGrantTypes.Add("authorization_code");
});
```

Grant-specific `RequireResourceGrantTypes` overrides the global `RequireResource`; a grant
listed in `RejectResourceGrantTypes` takes precedence over both and over
`RejectUnverifiedRefreshResources`. Rejection for an unsupported grant produces
`invalid_request`; other resource errors produce `invalid_target`.

For the authorization-code flow, the validated resources are carried through the login form
and bound to the authorization code. A token request may narrow them but not widen them;
omitting `resource` at the token endpoint reuses the resources granted with the code.
Custom `ILoginPageRenderer` implementations must render the `resource` hidden fields, and
custom `IAuthorizationCodeService` implementations should also implement
`IResourceBoundAuthorizationCodeService` to preserve the granted resources.

## PKCE (RFC 7636)

PKCE is opt-in:

```csharp
builder.Services.AddOAuthEndpointsSupport()
    .WithPkce();
```

When enabled, every authorization request must include `code_challenge` and
`code_challenge_method=S256`. `plain` is rejected unless `PkceOptions.AllowPlain` is enabled,
and the challenge parameter is optional only when `PkceOptions.Required` is set to `false`.
Missing or malformed values produce `invalid_request`, redirected to the client when the client
and redirect URI are valid. The library also renders the PKCE parameters as hidden fields on the
login page; a custom `ILoginPageRenderer` must preserve them.

The challenge is bound to the authorization code. At the token endpoint the client must send the
matching `code_verifier`: a missing or wrong verifier produces `invalid_grant`, and the code is
consumed. The default `InMemoryAuthorizationCodeService` implements
`IPkceBoundAuthorizationCodeService`; custom code stores must implement it as well, otherwise
`MapOAuthEndpoints()` throws at startup.

A client can build the challenge with `BASE64URL(SHA256(ASCII(code_verifier)))`. For manual
testing, the RFC 7636 Appendix B vector is:

```text
code_verifier  = dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk
code_challenge = E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM
code_challenge_method = S256
```

## Issuer (RFC 9207)

The `iss` authorization response parameter is enabled by configuring the issuer:

```csharp
builder.Services.AddOAuthEndpointsSupport()
    .WithIssuer("https://auth.example.com");
```

`iss` is added to authorization success and error redirects. The issuer must be an absolute
HTTPS URI without a query or a fragment; HTTP is accepted only for loopback addresses, and a
trailing slash is removed. When no issuer is configured, `iss` is not emitted.

## Authorization server metadata (RFC 8414)

Map the metadata endpoint after mapping the core endpoints:

```csharp
app.MapOAuthEndpoints()
   .MapMetadata();
```

`GET /.well-known/oauth-authorization-server` then returns the server metadata: `issuer`,
`authorization_endpoint`, `token_endpoint`, `response_types_supported`,
`grant_types_supported` (including custom grants), `token_endpoint_auth_methods_supported`,
`authorization_response_iss_parameter_supported`, and `code_challenge_methods_supported` when
PKCE is enabled. `introspection_endpoint` and `revocation_endpoint` are included only when
`.MapIntrospect()`/`.MapRevoke()` are called.

`MapMetadata()` requires `WithIssuer()` and throws `InvalidOperationException` otherwise. When
the issuer contains a path (for example `https://auth.example.com/tenant`), the document is also
served at `/.well-known/oauth-authorization-server/tenant`, and other suffixes return `404`. The
response is cacheable for five minutes.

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

With resource indicators enabled, add one or more `resource` parameters:

```bash
curl -i -u client:secret \
  -d grant_type=client_credentials \
  -d resource=https://api.example.com/ \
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

Open the authorization URL in a browser (the sample has PKCE enabled):

```text
http://127.0.0.1:5199/oauth/authorize?response_type=code&client_id=client&redirect_uri=http%3A%2F%2F127.0.0.1%3A5199%2Fcallback&state=demo&code_challenge=E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM&code_challenge_method=S256
```

Sign in as `alice` / `password`. The sample redirects to `/callback`, which displays
the one-time `code` and the echoed `state`. Exchange the code at the token endpoint with the
verifier from the PKCE test vector:

```bash
curl -i -u client:secret \
  -d grant_type=authorization_code \
  -d code="$CODE" \
  -d redirect_uri=http://127.0.0.1:5199/callback \
  -d code_verifier=dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk \
  http://127.0.0.1:5199/oauth/token
```

Authorization codes live for 60 seconds and are single-use. Reusing a code returns
`invalid_grant`. The login page is stateless: it posts the credentials and the
original OAuth parameters back to `/oauth/authorize` without cookies.

### introspect

Map the endpoint and register an `ITokenIntrospectionService`:

```csharp
app.MapOAuthEndpoints()
   .MapIntrospect();
```

```bash
curl -i -u client:secret \
  -d token="$ACCESS_TOKEN" \
  -d token_type_hint=access_token \
  http://127.0.0.1:5199/oauth/introspect
```

Active tokens produce `200` with `active: true` and metadata such as `client_id`,
`username`, `token_type`, `exp`, `iat`, `sub`, `aud`, `iss` and `jti`. Unknown,
expired, revoked, and other-client tokens produce `200 {"active": false}`.

### revoke

Map the endpoint and register an `ITokenRevocationService`:

```csharp
app.MapOAuthEndpoints()
   .MapRevoke();
```

```bash
curl -i -u client:secret \
  -d token="$REFRESH_TOKEN" \
  -d token_type_hint=refresh_token \
  http://127.0.0.1:5199/oauth/revoke
```

Revocation follows RFC 7009: successful and unknown-token requests return `200`
with an empty body. An invalid `token_type_hint` returns `400
unsupported_token_type`.

Both endpoints require client authentication with `client_secret_basic` and are
available only through the builder returned by `MapOAuthEndpoints()`. If the
corresponding service is not registered, mapping them throws
`InvalidOperationException` at startup.

### metadata

```bash
curl -i http://127.0.0.1:5199/.well-known/oauth-authorization-server
```

The sample enables all optional features (resource indicators, PKCE, issuer, and metadata)
and serves a Swagger UI at `/swagger` with the descriptions from `OAuth.Endpoints.OpenApi`.
Request localization is enabled with the `en`/`ru` cultures; `Accept-Language: ru` (or
`?culture=ru`) switches the login page and error descriptions to Russian.

## Host setup

```csharp
using OAuth.Endpoints;
using OAuth.Endpoints.Authentication;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOAuthEndpointsSupport()
    .WithResourceIndicators()
    .WithPkce()
    .WithIssuer("https://auth.example.com");

builder.Services.Configure<OAuthBasicSchemeOptions>(
    OAuthBasicAuthentication.SchemeName,
    options => options.PrincipalAbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5));

builder.Services.AddSingleton<IClientPrincipalFactory, MyClientPrincipalFactory>();
builder.Services.AddSingleton<IUserAuthenticator, MyUserAuthenticator>();
builder.Services.AddScoped<IAccessTokenFactory, MyAccessTokenFactory>();
builder.Services.AddSingleton<IPasswordGrantValidator, MyPasswordGrantValidator>();
builder.Services.AddSingleton<IRefreshTokenGrantValidator, MyRefreshTokenValidator>();

// Optional: enables /oauth/introspect and /oauth/revoke.
builder.Services.AddSingleton<ITokenIntrospectionService, MyTokenIntrospectionService>();
builder.Services.AddSingleton<ITokenRevocationService, MyTokenRevocationService>();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.MapOAuthEndpoints()
   .MapIntrospect()
   .MapRevoke()
   .MapMetadata();

app.Run();
```

`AddOAuthEndpointsSupport()` registers:

- the `OAuthBasic` authentication scheme as the default;
- the `AllowGrantType` and `RequireClient` authorization policies;
- `IMemoryCache`, `IHttpContextAccessor`, and `TimeProvider`;
- the token-request registry and keyed grant handlers, including `authorization_code`;
- the default in-memory `IAuthorizationCodeService` and `ILoginPageRenderer`;
- `IClientAccessor`.

The host is still responsible for registering the factories and validators listed above and for calling `UseAuthentication()` / `UseAuthorization()`. See [`samples/OAuth.Endpoints.Sample`](samples/OAuth.Endpoints.Sample) for a complete example.

### Host services

- **`IClientPrincipalFactory`** — looks up a client by id/secret and returns a `ClientPrincipal`. Populate `AllowedGrantTypes` with the grants that client may use. For `authorization_code`, also implement `FindByIdAsync(clientId, ct)` and populate `RedirectUris`.
- **`IAccessTokenFactory`** — creates an `AccessTokenResponse` for a subject identity. If it returns a non-empty `RefreshToken`, the library includes it in the response. When resource indicators are enabled, also implement `IResourceAwareAccessTokenFactory` so the requested resources can restrict the token audience.
- **`IResourceIndicatorValidator`** — optional. Validates and optionally narrows the `resource` values. The default implementation only checks the URI syntax.
- **`IPasswordGrantValidator`** — validates resource-owner credentials and returns a `ClaimsPrincipal` (or `null`).
- **`IRefreshTokenGrantValidator`** — validates a refresh token for a client id and returns the subject `ClaimsPrincipal` (or `null`). Issuance, storage, rotation, and revocation are host responsibilities.
- **`ITokenIntrospectionService`** — returns `TokenIntrospectionResult` for an active token, or `null` when the token is unknown, expired, revoked, or belongs to another client. Required by `MapIntrospect()`.
- **`ITokenRevocationService`** — revokes a token for the authenticated client. Return `false` when the server does not support revoking the requested token type (`unsupported_token_type`). Required by `MapRevoke()`.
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

The login page, HTML error pages, and OpenAPI descriptions use embedded resources:

- `src/OAuth.Endpoints/Resources/UiStrings.resx` — neutral English (core endpoints);
- `src/OAuth.Endpoints/Resources/UiStrings.ru.resx` — Russian (core endpoints);
- `src/OAuth.Endpoints.OpenApi/Resources/OpenApiStrings.resx` — neutral English (Swashbuckle descriptions);
- `src/OAuth.Endpoints.OpenApi/Resources/OpenApiStrings.ru.resx` — Russian (Swashbuckle descriptions).

OAuth `error` codes are stable and never translated. `error_description` follows
`CultureInfo.CurrentUICulture`, so it is localized in both token responses and
authorization redirects.

The library reads the current UI culture; the host configures request localization.
The library provides a helper that registers the supported `en`/`ru` cultures:

```csharp
using OAuth.Endpoints.Localization;

builder.Services.AddOAuthEndpointsLocalization(defaultCulture: "ru");
...
app.UseRequestLocalization();
```

The default culture is `en`; pass the `defaultCulture` argument to change it. An
optional `configure` callback runs after the library cultures are added, so the host
can add more cultures or override the defaults. The equivalent manual setup:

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
language, add `UiStrings.<culture>.resx` and `OpenApiStrings.<culture>.resx` next to
the existing resource files.

OpenAPI operation summaries, parameter/body/schema descriptions, response descriptions,
the `OAuth` tag, and the `OAuthBasic` security scheme are resolved when the Swagger
document is generated. Call `UseRequestLocalization()` before `UseSwagger()` so the
document follows the request culture (for example, `Accept-Language: ru`).

## OpenAPI / Swashbuckle

All endpoints mapped by the library carry OpenAPI metadata: the `OAuth` tag, stable
operation ids (`OAuthToken`, `OAuthAuthorizeGet`, `OAuthAuthorizePost`,
`OAuthIntrospect`, `OAuthRevoke`, `OAuthMetadata`), response status codes, and the
`OAuthBasic` authentication scheme on the endpoints that require client authentication.
This metadata removes empty tag groups and enables security requirements without host
filters.

The companion package `OAuth.Endpoints.OpenApi` adds the full Swashbuckle description —
form-urlencoded request bodies, RFC 6749/7662/7009 response schemas, the `WWW-Authenticate`
header, and the `OAuthBasic` HTTP Basic security scheme:

```csharp
using OAuth.Endpoints.OpenApi;

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.AddOAuthEndpoints());
...
app.UseSwagger();
app.UseSwaggerUI();
```

The package depends on `Swashbuckle.AspNetCore` 11.x and targets .NET 10.

## Logging

The library writes focused security and operational events through the standard
`ILogger` infrastructure. It never logs access tokens, refresh tokens,
authorization codes, passwords, client secrets, raw `Authorization` headers,
usernames, subjects, or full redirect URIs.

| Category | Level | Event |
|---|---|---|
| `OAuth.Endpoints.Authentication.OAuthBasicAuthenticationHandler` | Information | client authenticated successfully / authentication failed |
| `OAuth.Endpoints.Authorization.OAuthAuthorizationMiddlewareResultHandler` | Warning | policy failure with an OAuth error |
| `OAuth.Endpoints.TokenEndpoint` | Information | token issued / `invalid_grant` |
| `OAuth.Endpoints.TokenEndpoint` | Warning | malformed request, unsupported grant type, missing binder, invalid resource indicator |
| `OAuth.Endpoints.AuthorizationEndpoint` | Information | authorization code issued, login failed, user denied, missing credentials |
| `OAuth.Endpoints.AuthorizationEndpoint` | Warning | invalid authorization request, unreadable form, missing `IUserAuthenticator` |
| `OAuth.Endpoints.IntrospectionEndpoint` | Debug | introspection result (`active`) |
| `OAuth.Endpoints.RevocationEndpoint` | Information | revocation request processed |
| `OAuth.Endpoints.RevocationEndpoint` | Warning | unsupported token type hint |

Unhandled exceptions from host services are logged by ASP.NET Core; the library
does not duplicate them. Use standard `Logging:LogLevel` configuration to filter
categories:

```json
{
  "Logging": {
    "LogLevel": {
      "OAuth.Endpoints": "Information",
      "OAuth.Endpoints.IntrospectionEndpoint": "Debug"
    }
  }
}
```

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
| PKCE verifier missing or wrong at the token endpoint | `400` | `invalid_grant` |
| Invalid or unknown resource indicator | `400` | `invalid_target` |
| `resource` for a grant listed in `RejectResourceGrantTypes` | `400` | `invalid_request` |
| Unsupported revocation hint or token type | `400` | `unsupported_token_type` |

`/oauth/authorize` also returns OAuth errors. If the client or redirect URI is
invalid, it responds with `400` and does not redirect. For other errors it
redirects to the validated `redirect_uri` with `error`, the original `state`, and
(RFC 9207) `iss` when an issuer is configured:

| Situation | `error` |
|---|---|
| `response_type` is not `code` | `unsupported_response_type` |
| Client may not use `authorization_code` | `unauthorized_client` |
| User pressed Cancel | `access_denied` |
| PKCE challenge missing, malformed, or method unsupported | `invalid_request` |

A `401` response also includes `WWW-Authenticate: Basic realm="oauth"`.

All OAuth responses include:

```text
Cache-Control: no-store
Pragma: no-cache
```

## Project layout

```text
src/OAuth.Endpoints/                  core library
src/OAuth.Endpoints.OpenApi/          Swashbuckle descriptions (OAuth.Endpoints.OpenApi)
samples/OAuth.Endpoints.Sample/       runnable demo host
tests/OAuth.Endpoints.Tests/          xUnit unit and integration tests
tests/OAuth.Endpoints.OpenApi.Tests/  Swashbuckle document generation tests
```

## Build and test

```bash
dotnet build OAuth.Endpoints.sln
dotnet test OAuth.Endpoints.sln
```

The test project uses xUnit and `Microsoft.AspNetCore.Mvc.Testing`. Keep that package on 10.x for this `net10.0` project; 11.x targets `net11.0`.

## Releasing

CI (`.github/workflows/ci.yml`) builds and tests every push to `main` and every pull request.

Publishing (`.github/workflows/publish.yml`) runs when a GitHub Release is published:

1. Update `<Version>` in the project you want to publish:
   - `src/OAuth.Endpoints/OAuth.Endpoints.csproj` for the core package;
   - `src/OAuth.Endpoints.OpenApi/OAuth.Endpoints.OpenApi.csproj` for the OpenApi package.
   When publishing both packages, their versions must match.
2. Merge the change into `main` and wait for CI.
3. Publish a GitHub Release with a tag matching the version:
   - `v2.2.0` publishes both packages;
   - `openapi-v2.2.1` publishes only `OAuth.Endpoints.OpenApi`.

The workflow checks that the release tag matches the selected package version(s), runs
the tests, packs the selected package(s), and pushes the `.nupkg` and `.snupkg` files to
nuget.org using NuGet Trusted Publishing (OIDC). It uses the `NUGET_USER` repository
variable and the `nuget` GitHub environment; configure the matching policy on nuget.org.

To retry a failed or partial publish without recreating the release, run the workflow
manually (Actions → Publish → Run workflow) and pass the release tag, for example
`v2.0.0` or `openapi-v2.2.1`. Existing packages are skipped with `--skip-duplicate`.

## Current limitations

- Only `client_secret_basic` is supported. `client_secret_post` and public clients are not implemented.
- No `scope` handling and no consent screen.
- PKCE is opt-in; when enabled, `plain` is rejected by default and `authorization_code` requires a challenge.
- Password grant is legacy/deprecated in OAuth 2.1; it is provided for compatibility and demos.
- Token storage, introspection, and revocation are host responsibilities. The library provides the `/oauth/introspect` and `/oauth/revoke` endpoints but does not store or validate tokens itself.
- Revoking a self-contained JWT access token does not make the JWT invalid for consumers that only verify its signature; resource servers must consult revocation/introspection state when that matters.
- The default `IAuthorizationCodeService` is in-memory and single-instance. Use a distributed store for multi-node deployments. Custom stores must implement `IPkceBoundAuthorizationCodeService` when PKCE is enabled.
- Authorization codes expire after 60 seconds and are single-use.
- The login page is a minimal built-in HTML form; replace `ILoginPageRenderer` to customize it. Custom renderers must preserve the `resource` and PKCE hidden fields when those features are enabled.
- `resource` is rejected for `refresh_token` by default; the host must define and verify refresh-token resource policy if it needs that behavior.
- RFC 8414 metadata is served only after `.MapMetadata()` and requires `WithIssuer()`; endpoint URLs are built from the issuer and the fixed `/oauth` paths.
- Endpoint paths and policy/scheme names are fixed (`/oauth/token`, `/oauth/authorize`, `/oauth/introspect`, `/oauth/revoke`, `/.well-known/oauth-authorization-server`, `AllowGrantType`, `RequireClient`, `OAuthBasic`).

## Security notes

The sample host uses hard-coded demo credentials and a fixed signing key. Do not reuse them in production.

For a real deployment:

- run behind HTTPS;
- use a persistent, protected refresh-token store and a distributed authorization-code store;
- validate clients and users against real credentials;
- register exact redirect URIs and keep them in sync with `ClientPrincipal.RedirectUris`;
- decide refresh-token rotation/revocation policy in the host;
- restrict access to `/oauth/introspect` and `/oauth/revoke` to trusted clients and rate-limit them;
- consider adding rate limiting and brute-force protection to the login page;
- avoid logging tokens, authorization codes, or client secrets.

## License

MIT. See [LICENSE](LICENSE).
