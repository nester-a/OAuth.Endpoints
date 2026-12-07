using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;

namespace OAuth.Endpoints.Tests.Integration;

public sealed class LoggingTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task InvalidClientCredentials_LogsInformationWithoutSecret()
    {
        var logs = new CapturingLoggerProvider();
        using var loggingFactory = CreateLoggingFactory(logs);
        using var client = loggingFactory.CreateClient();

        using var response = await PostFormAsync(
            client,
            "/oauth/token",
            ("client", "wrong-secret"),
            new Dictionary<string, string> { ["grant_type"] = "client_credentials" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(logs.Entries, entry =>
            entry.Level == LogLevel.Information &&
            entry.Category.Contains("OAuthBasicAuthenticationHandler", StringComparison.Ordinal) &&
            entry.Message.Contains("Client authentication failed", StringComparison.Ordinal));
        Assert.DoesNotContain(logs.Entries, entry =>
            entry.Message.Contains("wrong-secret", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TokenIssued_LogsInformationWithClientAndGrantType()
    {
        var logs = new CapturingLoggerProvider();
        using var loggingFactory = CreateLoggingFactory(logs);
        using var client = loggingFactory.CreateClient();

        var tokens = await GetPasswordGrantTokensAsync(client);

        var entry = Assert.Single(
            logs.Entries,
            entry => entry.Category == "OAuth.Endpoints.TokenEndpoint" &&
                     entry.Level == LogLevel.Information);
        Assert.Contains("Access token issued", entry.Message);
        Assert.Contains("'client'", entry.Message);
        Assert.Contains("'password'", entry.Message);
        Assert.DoesNotContain(logs.Entries, entry =>
            entry.Message.Contains(tokens.AccessToken, StringComparison.Ordinal));
    }

    [Fact]
    public async Task UnsupportedGrantType_LogsWarning()
    {
        var logs = new CapturingLoggerProvider();
        using var loggingFactory = CreateLoggingFactory(logs);
        using var client = loggingFactory.CreateClient();

        using var response = await PostFormAsync(
            client,
            "/oauth/token",
            ("client", "secret"),
            new Dictionary<string, string> { ["grant_type"] = "implicit" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(logs.Entries, entry =>
            entry.Level == LogLevel.Warning &&
            entry.Category.Contains("OAuthAuthorizationMiddlewareResultHandler", StringComparison.Ordinal) &&
            entry.Message.Contains("unsupported_grant_type", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RevocationAndIntrospection_LogAtExpectedLevels()
    {
        var logs = new CapturingLoggerProvider();
        using var loggingFactory = CreateLoggingFactory(logs);
        using var client = loggingFactory.CreateClient();
        var tokens = await GetPasswordGrantTokensAsync(client);

        using var revokeResponse = await PostFormAsync(
            client,
            "/oauth/revoke",
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["token"] = tokens.RefreshToken,
                ["token_type_hint"] = "refresh_token",
            });
        Assert.Equal(HttpStatusCode.OK, revokeResponse.StatusCode);

        using var introspectResponse = await PostFormAsync(
            client,
            "/oauth/introspect",
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["token"] = tokens.AccessToken,
                ["token_type_hint"] = "access_token",
            });
        Assert.Equal(HttpStatusCode.OK, introspectResponse.StatusCode);

        Assert.Contains(logs.Entries, entry =>
            entry.Level == LogLevel.Information &&
            entry.Category == "OAuth.Endpoints.RevocationEndpoint" &&
            entry.Message.Contains("Token revocation request processed", StringComparison.Ordinal));
        Assert.Contains(logs.Entries, entry =>
            entry.Level == LogLevel.Debug &&
            entry.Category == "OAuth.Endpoints.IntrospectionEndpoint" &&
            entry.Message.Contains("active=True", StringComparison.Ordinal));
    }

    [Fact]
    public async Task InvalidResourceIndicator_LogsWarningWithoutResourceUri()
    {
        var logs = new CapturingLoggerProvider();
        using var loggingFactory = CreateLoggingFactory(logs);
        using var client = loggingFactory.CreateClient();

        using var response = await PostFormAsync(
            client,
            "/oauth/token",
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["resource"] = "https://secret.example.com/#fragment",
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(logs.Entries, entry =>
            entry.Level == LogLevel.Warning &&
            entry.Category == "OAuth.Endpoints.TokenEndpoint" &&
            entry.Message.Contains("invalid resource indicator", StringComparison.Ordinal));
        Assert.DoesNotContain(logs.Entries, entry =>
            entry.Message.Contains("secret.example.com", StringComparison.Ordinal));
    }

    private WebApplicationFactory<Program> CreateLoggingFactory(CapturingLoggerProvider logs)
    {
        return factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging =>
            {
                logging.SetMinimumLevel(LogLevel.Debug);
                logging.AddProvider(logs);
            });
        });
    }

    private static async Task<(string AccessToken, string RefreshToken)> GetPasswordGrantTokensAsync(HttpClient client)
    {
        using var response = await PostFormAsync(
            client,
            "/oauth/token",
            ("client", "secret"),
            new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["username"] = "alice",
                ["password"] = "password",
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        return (
            root.GetProperty("access_token").GetString()!,
            root.GetProperty("refresh_token").GetString()!);
    }

    private static async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client,
        string path,
        (string ClientId, string Secret)? credentials,
        IReadOnlyDictionary<string, string> values)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new FormUrlEncodedContent(values),
        };

        if (credentials is { } value)
        {
            request.Headers.Authorization = Basic(value.ClientId, value.Secret);
        }

        return await client.SendAsync(request);
    }

    private static AuthenticationHeaderValue Basic(string clientId, string secret)
    {
        var value = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{clientId}:{secret}"));
        return new AuthenticationHeaderValue("Basic", value);
    }

    private sealed record LogEntry(string Category, LogLevel Level, string Message);

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly ConcurrentQueue<LogEntry> entries = new();

        public IReadOnlyList<LogEntry> Entries => entries.ToArray();

        public ILogger CreateLogger(string categoryName)
        {
            return new CapturingLogger(this, categoryName);
        }

        public void Dispose()
        {
        }

        private void Add(LogEntry entry)
        {
            entries.Enqueue(entry);
        }

        private sealed class CapturingLogger(CapturingLoggerProvider provider, string category) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                provider.Add(new LogEntry(category, logLevel, formatter(state, exception)));
            }
        }
    }
}
