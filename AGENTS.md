# AGENTS.md

## What this is

- Single project: a .NET 10 **library** (not a runnable app) with building blocks for an OAuth 2.0 token endpoint. No `Program.cs`, no tests, no CI, no `global.json` (any .NET 10 SDK; validated with 10.0.404).
- Public entrypoints are in `src/OAuthEndpoints.cs`:
  - `AddOAuthEndpointsSupport()` — DI/authentication/authorization/token-request setup.
  - `MapOAuthEndpoints()` — maps `POST /oauth/token`.
- Namespaces mirror folders under `OAuth.Endpoints.*`; the project root namespace is `OAuth.Endpoints`.

## Build and verify

- `dotnet build OAuth.Endpoints.sln` is the intended check.
- The csproj uses `Microsoft.NET.Sdk.Web` but is a library; `<OutputType>Library</OutputType>` is set, so a normal build works without `Program.cs`.
- There is no test project; `dotnet test` verifies nothing. Use a scratch host/probe for behavior checks.
- Result creation lives in `OAuthResultsFactory.CreateTokenResult` / `OAuthResultsFactory.CreteError` (the `CreteError` typo is the real API). Do not reintroduce the old `TokenResult`/`ErrorResult` types.

## How the flow is wired

- Auth scheme `OAuthBasic` (`Authentication/OAuthBasicAuthenticationHandler.cs`): parses `Authorization: Basic`, splits credentials on the first `:`, calls `IClientPrincipalFactory`, and caches the principal in `IMemoryCache` keyed by the **raw base64 credentials**. Cache lifetime comes from `OAuthBasicSchemeOptions.PrincipalAbsoluteExpirationRelativeToNow`; when it is unset the code calls `memoryCache.Set(..., TimeSpan.Zero)`, which throws `ArgumentOutOfRangeException` for every successful Basic auth. The option must be configured.
- Authorization policy `AllowGrantType` (`Authorization/AllowGrantTypeHandler.cs`): reads `grant_type` from the **request form** and checks `ClientPrincipal.AllowedGrantTypes` against it.
- Handler dispatch (`Services/HandlersSet.cs`): looks up a keyed `ITokenRequestHandler` via `IServiceProvider.GetKeyedService` under `KeyPrefixes.Handlers + grantType`. `AddOAuthEndpointsSupport()` registers `DefaultTokenRequestHandler` for `client_credentials`; other handlers can be added with `AddTokenRequestHandler<T>(grantType)`. A new grant type also needs its form binder registered in `TokenRequestRegistry`.
- Token requests (`Http/TokenRequestRegistry.cs`): maps `grant_type` to an explicit binder `Func<IFormCollection, TokenRequest?>`. Each request type exposes a static `Bind(IFormCollection)` method (see `ClientCredentialsRequest.Bind`); `AddOAuthEndpointsSupport()` registers `client_credentials`. No reflection or JSON binding is used for token requests.
- `AddOAuthEndpointsSupport()` is incomplete for a host. It adds the scheme, policy, token-request registry, `HandlersSet`, the default `client_credentials` handler, and `IClientAccessor`, but the host must also register authentication/authorization services (`AddAuthentication`/`AddAuthorization`), `IMemoryCache`, `IHttpContextAccessor`, an `IClientPrincipalFactory`, and an `IAccessTokenFactory`. None of the factories have implementations in this repo.

## Gotchas

- OAuth failure semantics are not finished: `OAuthFailureReason` is never translated into an OAuth error body, so policy failures surface as a plain 403; auth `Fail(...)` results yield the framework's generic challenge response instead of an `invalid_client` JSON error.
- The token endpoint accepts only `application/x-www-form-urlencoded`. Grant types are bound by explicit `Bind(IFormCollection)` methods registered in `TokenRequestRegistry`; do not reintroduce JSON binding unless it is added as an explicit second mode.
- `OAuthResult` writes its `[JsonExtensionData]` dictionary as the response body; there are no typed token/error DTOs. Extend responses through `OAuthResultsFactory`, not new result classes.
- `OAuthErrors` is internal, but `OAuthError` and `OAuthResultsFactory` are public. `ClientClaimTypes` constants are RFC 6749 URLs; grant-type sets on `ClientPrincipal` contain plain strings such as `"client_credentials"`.
- `IAccessTokenFactory` lives in `Services/ITokenFactory.cs` (file name does not match the type).
- Comments in this codebase are sometimes Russian; match the surrounding style when editing.
