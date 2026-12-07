using System.Globalization;
using Microsoft.AspNetCore.Localization;
using OAuth.Endpoints;
using OAuth.Endpoints.Authentication;
using OAuth.Endpoints.Sample;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOAuthEndpointsSupport()
    .WithResourceIndicators()
    .WithPkce()
    .WithIssuer("http://127.0.0.1:5199");
builder.Services.Configure<OAuthBasicSchemeOptions>(OAuthBasicAuthentication.SchemeName, options =>
{
    options.PrincipalAbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
});
builder.Services.AddSingleton<InMemoryClientPrincipalFactory>();
builder.Services.AddSingleton<IClientPrincipalFactory>(
    services => services.GetRequiredService<InMemoryClientPrincipalFactory>());
builder.Services.AddSingleton<InMemoryRefreshTokenStore>();
builder.Services.AddSingleton<IRefreshTokenGrantValidator>(
    services => services.GetRequiredService<InMemoryRefreshTokenStore>());
builder.Services.AddSingleton<InMemoryTokenRegistry>();
builder.Services.AddSingleton<ITokenIntrospectionService>(
    services => services.GetRequiredService<InMemoryTokenRegistry>());
builder.Services.AddSingleton<ITokenRevocationService>(
    services => services.GetRequiredService<InMemoryTokenRegistry>());
builder.Services.AddScoped<IAccessTokenFactory, JwtAccessTokenFactory>();
builder.Services.AddSingleton<InMemoryPasswordGrantValidator>();
builder.Services.AddSingleton<IPasswordGrantValidator>(
    services => services.GetRequiredService<InMemoryPasswordGrantValidator>());
builder.Services.AddSingleton<IUserAuthenticator>(
    services => services.GetRequiredService<InMemoryPasswordGrantValidator>());

var app = builder.Build();

var supportedCultures = new[] { new CultureInfo("en"), new CultureInfo("ru") };
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("en"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures,
});

app.UseAuthentication();
app.UseAuthorization();
app.MapOAuthEndpoints()
    .MapIntrospect()
    .MapRevoke()
    .MapMetadata();

app.MapGet("/callback", (string? code, string? state, string? error) =>
{
    if (!string.IsNullOrEmpty(error))
    {
        return Results.Text($"Authorization error: {error}\nState: {state}");
    }

    return Results.Text(
        $"Authorization code: {code}\n" +
        $"State: {state}\n\n" +
        "Exchange it with:\n" +
        $"curl -u client:secret -d grant_type=authorization_code -d code={code} " +
        "-d redirect_uri=http://127.0.0.1:5199/callback " +
        "-d code_verifier=<the verifier you used> " +
        "http://127.0.0.1:5199/oauth/token");
});

app.Run();

public partial class Program { }
