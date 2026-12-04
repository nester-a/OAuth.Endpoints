# AGENTS.md

## What this is

- .NET 10 **library** for an OAuth 2.0 token endpoint, a runnable sample host in `samples/OAuth.Endpoints.Sample`, and xUnit tests in `tests/OAuth.Endpoints.Tests`. The library itself has no `Program.cs`; there is no CI and no `global.json` (any .NET 10 SDK; validated with 10.0.404).
- Public entrypoints are in `src/OAuthEndpoints.cs`:
  - `AddOAuthEndpointsSupport()` — DI/authentication/authorization/token-request setup.
  - `MapOAuthEndpoints()` — maps `POST /oauth/token`.
- Namespaces mirror folders under `OAuth.Endpoints.*`; the project root namespace is `OAuth.Endpoints`.

## Build and verify

- `dotnet build OAuth.Endpoints.sln` is the intended check.
- The library csproj uses `Microsoft.NET.Sdk.Web` but is a library; `<OutputType>Library</OutputType>` is set, so a normal build works without `Program.cs`.
- Smoke-test the endpoint with the sample host:
  ```bash
  dotnet run --project samples/OAuth.Endpoints.Sample --urls http://127.0.0.1:5199
  curl -i -u client:secret -d grant_type=client_credentials http://127.0.0.1:5199/oauth/token
  ```
  Demo credentials are `client` / `secret`; the password grant uses `alice` / `password`. A successful response contains `access_token`, `expires_in`, `token_type`.
- Tests are xUnit + `WebApplicationFactory` and cover the token flow, request registry, result factory, authorization handler, and options validation:
  - all: `dotnet test OAuth.Endpoints.sln`
  - focused: `dotnet test tests/OAuth.Endpoints.Tests --filter FullyQualifiedName~TokenEndpointTests`
  - `Microsoft.AspNetCore.Mvc.Testing` must stay on 10.x for this `net10.0` project; 11.x targets `net11.0`.
  - `samples/.../Program.cs` has `public partial class Program { }` so tests can use `WebApplicationFactory<Program>`.
- Package: `dotnet pack src/OAuth.Endpoints.csproj -c Release -o <dir>` produces `OAuth.Endpoints.0.3.0.nupkg`/`.snupkg` with `README.md` and `LICENSE`; the package is MIT-licensed.
- Result creation lives in `OAuthResultsFactory.CreateTokenResult` / `OAuthResultsFactory.CreteError` (the `CreteError` typo is the real API). Do not reintroduce the old `TokenResult`/`ErrorResult` types.

## How the flow is wired

- Auth scheme `OAuthBasic` (`Authentication/OAuthBasicAuthenticationHandler.cs`): parses `Authorization: Basic`, Base64-decodes, splits on the first `:`, applies RFC 6749 Appendix B form-urlencoded decoding to `client_id`/`client_secret`, calls `IClientPrincipalFactory`, and caches the principal in `IMemoryCache` keyed by a **SHA-256 hash of the raw base64 credentials** (the secret is not used as a cache key). Cache lifetime comes from `OAuthBasicSchemeOptions.PrincipalAbsoluteExpirationRelativeToNow`; when it is null, principal caching is disabled. Non-null values must be positive (enforced by options validation). On challenge it returns `401` with `WWW-Authenticate: Basic realm="oauth"` and an `invalid_client` JSON body.
- Authorization policy `AllowGrantType` (`Authorization/AllowGrantTypeHandler.cs`): reads `grant_type` from the **request form**, checks that a handler exists (else `unsupported_grant_type`), then checks `ClientPrincipal.AllowedGrantTypes` (else `unauthorized_client`), and fails with `OAuthFailureReason`. It takes `HandlersSet`, so the handler is scoped.
- `Authorization/OAuthAuthorizationMiddlewareResultHandler.cs` turns policy failures carrying `OAuthFailureReason` into OAuth JSON responses (`400`); other authorization results fall back to the framework handler.
- Handler dispatch (`Services/HandlersSet.cs`): looks up a keyed `ITokenRequestHandler` via `IServiceProvider.GetKeyedService` under `KeyPrefixes.Handlers + grantType`. `AddOAuthEndpointsSupport()` registers handlers for `client_credentials`, `password`, and `refresh_token`. Add a custom grant with `AddTokenRequestGrant<TRequest, THandler>(grantType, binder)`, which registers both the binder and the keyed handler; `AddTokenRequestHandler<T>` remains available for handler-only registration.
- Token requests (`Http/TokenRequestRegistry.cs`): maps `grant_type` to an explicit binder `Func<IFormCollection, TokenRequest?>`. Each request type exposes a static `Bind(IFormCollection)` method (see `ClientCredentialsRequest.Bind`); `AddOAuthEndpointsSupport()` registers `client_credentials`, `password`, and `refresh_token`. No reflection or JSON binding is used for token requests.
- Password grant (`Http/PasswordRequest.cs`, `Services/PasswordTokenRequestHandler.cs`): requires a host-provided `IPasswordGrantValidator` (returns `ClaimsPrincipal?`); the sample accepts `alice` / `password`. The client still authenticates with Basic.
- Refresh-token grant (`Http/RefreshTokenRequest.cs`, `Services/RefreshTokenRequestHandler.cs`): requires a host-provided `IRefreshTokenGrantValidator` receiving `(refreshToken, clientId)` and returning `ClaimsPrincipal?`. The sample uses a one-time, client-bound in-memory store and issues refresh tokens from the password/refresh flows.
- `AddOAuthEndpointsSupport()` registers the `OAuthBasic` scheme as the default, the authorization policy, `IMemoryCache`, `IHttpContextAccessor`, the token-request registry, `HandlersSet`, the default `client_credentials`/`password`/`refresh_token` handlers, and `IClientAccessor`. The host still must register an `IClientPrincipalFactory`, an `IAccessTokenFactory`, and the validators it exposes (`IPasswordGrantValidator`, `IRefreshTokenGrantValidator`), and call `UseAuthentication()`/`UseAuthorization()`. The sample host shows the full wiring.

## Gotchas

- Auth/authz failures now produce OAuth JSON: challenge → `401 invalid_client` + `WWW-Authenticate`; policy failure → `400` via `OAuthAuthorizationMiddlewareResultHandler`; unknown grant → `unsupported_grant_type`; known but disallowed grant → `unauthorized_client`. All `OAuthResult` responses set `Cache-Control: no-store` and `Pragma: no-cache`.
- Only `client_secret_basic` is supported. `client_secret_post` and public clients are not implemented; treat that as a deliberate limitation until added.
- Password grant is legacy/deprecated in OAuth 2.1; it is implemented for compatibility/demo. It has no `scope` support, and `AddOAuthEndpointsSupport()` registers the handler unconditionally, so a host that exposes password grant must register `IPasswordGrantValidator`.
- Refresh token issuance, storage, rotation, and revocation are the host's responsibility; the library only validates via `IRefreshTokenGrantValidator`. There is no `scope` support. The sample store uses one-time tokens bound to the client id, so reusing a refresh token returns `invalid_grant`.
- The token endpoint accepts only `application/x-www-form-urlencoded`. Grant types are bound by explicit `Bind(IFormCollection)` methods registered in `TokenRequestRegistry`; do not reintroduce JSON binding unless it is added as an explicit second mode.
- `OAuthResult` serializes its read-only `Data` dictionary directly as the response body and sets `Cache-Control: no-store`/`Pragma: no-cache`; there are no typed token/error DTOs. Extend responses through `OAuthResultsFactory`, not new result classes. (`[JsonExtensionData]` with the parameterized constructor breaks under .NET 10 STJ.)
- `OAuthErrors` is internal, but `OAuthError` and `OAuthResultsFactory` are public. Grant-type sets on `ClientPrincipal` contain plain strings such as `"client_credentials"`.
- `IAccessTokenFactory` lives in `Services/ITokenFactory.cs` (file name does not match the type).
- Comments in this codebase are sometimes Russian; match the surrounding style when editing.
