using OAuth.Endpoints;
using OAuth.Endpoints.Authentication;
using OAuth.Endpoints.Sample;
using OAuth.Endpoints.Security;
using OAuth.Endpoints.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOAuthEndpointsSupport();
builder.Services.Configure<OAuthBasicSchemeOptions>(OAuthBasicAuthentication.SchemeName, options =>
{
    options.PrincipalAbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
});
builder.Services.AddSingleton<IClientPrincipalFactory, InMemoryClientPrincipalFactory>();
builder.Services.AddSingleton<IAccessTokenFactory, JwtAccessTokenFactory>();
builder.Services.AddSingleton<IPasswordGrantValidator, InMemoryPasswordGrantValidator>();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.MapOAuthEndpoints();

app.Run();

public partial class Program { }
