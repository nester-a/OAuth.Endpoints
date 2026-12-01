# AGENTS.md

## What this is

- Single project: a .NET 10 **library** (not a runnable app) with building blocks for an OAuth 2.0 token endpoint. No `Program.cs`, no tests, no CI, no `global.json` (any .NET 10 SDK; validated with 10.0.404).
- Public entrypoints are in `src/OAuthEndpoints.cs`:
  - `AddOAuthEndpointsSupport()` — DI/authentication/authorization/JSON setup.
  - `MapOAuthEndpoints()` — maps `POST /oauth/token`.
- Namespaces mirror folders under `OAuth.Endpoints.*`; the project root namespace is `OAuth.Endpoints`.

## Build and verify

- `dotnet build OAuth.Endpoints.sln` is the intended check.
- The csproj uses `Microsoft.NET.Sdk.Web` but has no entry point, so a plain build fails with `CS5001`. Build the library with `dotnet build src/OAuth.Endpoints.csproj -p:OutputType=Library`, or add `<OutputType>Library</OutputType>` to the csproj.
- There is no test project; `dotnet test` verifies nothing. Use a scratch host/probe for behavior checks.
- Known WIP: `Services/DefaultTokenRequestHandler.cs` still references the removed `ErrorResult`/`TokenResult`, so the working tree does not compile. Result creation moved to `OAuthResultsFactory.CreateTokenResult` / `OAuthResultsFactory.CreteError` (the `CreteError` typo is the real API). Do not reintroduce the old types.

## How the flow is wired

- Auth scheme `OAuthBasic` (`Authentication/OAuthBasicAuthenticationHandler.cs`): parses `Authorization: Basic`, splits credentials on the first `:`, calls `IClientPrincipalFactory`, and caches the principal in `IMemoryCache` keyed by the **raw base64 credentials**. Cache lifetime comes from `OAuthBasicSchemeOptions.PrincipalAbsoluteExpirationRelativeToNow`; when it is unset the code calls `memoryCache.Set(..., TimeSpan.Zero)`, which throws `ArgumentOutOfRangeException` for every successful Basic auth. The option must be configured.
- Authorization policy `AllowGrantType` (`Authorization/AllowGrantTypeHandler.cs`): reads `grant_type` from the **request form** and checks `ClientPrincipal.AllowedGrantTypes` against it.
- Handler dispatch (`Services/HandlersSet.cs`): looks up a keyed `ITokenRequestHandler` under `KeyPrefixes.Handlers + grantType` via `IKeyedServiceProvider`. No handler is registered, and `KeyPrefixes`/`TryGetHandler` are internal, so a grant type cannot currently be completed from another assembly.
- JSON (`Json/TokenRequestResolver.cs`): a static mutable singleton. It registers derived grant types with `AddDerivedGrantType<T>(grantType)` and force-renames every `TokenRequest` property to snake_case, **overwriting `[JsonPropertyName]`**. `AddOAuthEndpointsSupport()` registers `client_credentials`.
- `AddOAuthEndpointsSupport()` is incomplete for a host. It adds the scheme, policy, JSON resolver, and `IClientAccessor`, but the host must also register authentication/authorization services (`AddAuthentication`/`AddAuthorization`), `IMemoryCache`, `IHttpContextAccessor`, an `IClientPrincipalFactory`, an `IAccessTokenFactory`, and keyed handlers. None of the factories/handlers have implementations in this repo.

## Gotchas

- OAuth failure semantics are not finished: `OAuthFailureReason` is never translated into an OAuth error body, so policy failures surface as a plain 403; auth `Fail(...)` results yield the framework's generic challenge response instead of an `invalid_client` JSON error.
- Grant-type wire binding is inconsistent: the authorization handler reads form data, while the endpoint binds a JSON `TokenRequest`; the resolver uses `GrantType` (PascalCase) as the polymorphic discriminator, so a standard `{"grant_type":"client_credentials"}` payload throws `NotSupportedException`, and serialization emits both `GrantType` and `grant_type`. Test the actual payload before changing either side.
- `OAuthResult` writes its `[JsonExtensionData]` dictionary as the response body; there are no typed token/error DTOs. Extend responses through `OAuthResultsFactory`, not new result classes.
- `OAuthErrors` is internal, but `OAuthError` and `OAuthResultsFactory` are public. `ClientClaimTypes` constants are RFC 6749 URLs; grant-type sets on `ClientPrincipal` contain plain strings such as `"client_credentials"`.
- `IAccessTokenFactory` lives in `Services/ITokenFactory.cs` (file name does not match the type).
- Comments in this codebase are sometimes Russian; match the surrounding style when editing.
