using Microsoft.AspNetCore.TestHost;
using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SageAdminApi.AppFunctions.Interfaces;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.CompanyApi;

namespace SageAdminApi.Tests.Infrastructure;

/// <summary>Captures password-reset tokens instead of sending email.</summary>
public sealed class CapturingNotifier : IPasswordResetNotifier
{
    public ConcurrentDictionary<string, string> LastTokenByEmail { get; } = new(StringComparer.OrdinalIgnoreCase);
    public int SentCount;

    public Task SendAsync(string email, string firstName, string rawToken, DateTime expiresAtUtc, CancellationToken ct = default)
    {
        LastTokenByEmail[email] = rawToken;
        Interlocked.Increment(ref SentCount);
        return Task.CompletedTask;
    }
}

/// <summary>A throw-away database plus an in-memory API host wired to it (fast password hashing, no rate-limit noise).</summary>
public sealed class ApiFixture : IAsyncLifetime
{
    public const string CollectionName = "Api";
    public const string JwtKey = "test-only-signing-key-0123456789-abcdef";
    public const string Issuer = "sage.admin";
    public const string Audience = "sage.admin.app";

    private readonly SqlServerFixture _sql = new();
    public CapturingNotifier Notifier { get; } = new();
    /// <summary>Answers instead of the real company API.</summary>
    public CompanyApiStub CompanyApi { get; } = new();
    /// <summary>Order form PDFs used by the tests (not the real storage folder).</summary>
    public static string OrderFormsPath { get; } = Path.Combine(Path.GetTempPath(), "sage-tests-order-forms", "admin-" + Guid.NewGuid().ToString("N")[..8]);
    /// <summary>This run's logo folder (OrderFormPdf:LogoPath).</summary>
    public static string LogosPath { get; } = Path.Combine(Path.GetTempPath(), "sage-tests-logos", "admin-" + Guid.NewGuid().ToString("N")[..8]);
    public WebApplicationFactory<Program> Factory { get; private set; } = default!;
    public IDatabaseFunctions Db { get; private set; } = default!;
    public string ConnectionString => _sql.ConnectionString;

    public async Task InitializeAsync()
    {
        await _sql.InitializeAsync();
        Db = TestDb.Create(_sql.ConnectionString);
        Factory = CreateFactory();
    }

    public WebApplicationFactory<Program> CreateFactory(Dictionary<string, string?>? overrides = null)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.ConfigureAppConfiguration((_, cfg) =>
            {
                var values = new Dictionary<string, string?>
                {
                    ["DatabaseSettings:ConnectionString"] = _sql.ConnectionString,
                    ["DatabaseSettings:MaxRetryCount"] = "0",
                    ["JwtIssuerOptions:SecurityKey"] = JwtKey,
                    ["AuthSettings:PasswordHashIterations"] = "1000",
                    ["AuthSettings:RefreshCookieSecure"] = "false",
                    ["RateLimiting:AuthPermitPerMinute"] = "100000",
                    ["Serilog:FilePath"] = Path.Combine(Path.GetTempPath(), "sage-tests-logs"),
                    ["OrderFormPdf:StoragePath"] = OrderFormsPath,
                    ["OrderFormPdf:LogoPath"] = LogosPath,
                    // The company API: never the real server (CompanyApi answers instead).
                    ["CompanyApi:BaseUrl"] = "https://company-api.test/WebApplication",
                    ["CompanyApi:Username"] = "sage@company-api.test",
                    ["CompanyApi:Password"] = "test-password",
                    ["CompanyApi:Endpoints:Login:TokenId"] = "111",
                    ["CompanyApi:Endpoints:Login:TokenPassword"] = "test-token-password",
                };
                if (overrides != null) foreach (var kv in overrides) values[kv.Key] = kv.Value;
                cfg.AddInMemoryCollection(values);
            });
            b.ConfigureTestServices(s =>
            {
                s.RemoveAll<IPasswordResetNotifier>();
                s.AddSingleton<IPasswordResetNotifier>(Notifier);
                s.AddHttpClient(CompanyApiClient.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => CompanyApi);
            });
        });
    }

    /// <summary>Cookies are handled manually by the tests so they can replay old refresh tokens.</summary>
    public HttpClient CreateClient() => Factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false, AllowAutoRedirect = false });

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        await _sql.DisposeAsync();
    }
}

[CollectionDefinition(ApiFixture.CollectionName)]
public class ApiCollection : ICollectionFixture<ApiFixture> { }
