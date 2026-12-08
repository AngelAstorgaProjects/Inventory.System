using Inventory.System.Application.Interfaces.Reports;
using Inventory.System.Tests.Unit.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Inventory.System.Tests.Integration.Infrastructure;

// The API in memory, against a Flyway-migrated database: appsettings.Test.json, or INVENTORY_TEST_DB in CI.
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string AllowedOrigin = "http://localhost:5173";
    public const string ReportRunKey = "test-only-report-key-with-32-chars";

    public FakeReportEmailSender Emails { get; } = new();

    private readonly string _connectionString = ReadConnectionString();

    public NpgsqlDataSource DataSource
    {
        get
        {
            var dataSource = Services.GetRequiredService<NpgsqlDataSource>();

            // Never write test data if the override did not reach the API.
            if (DatabaseName(dataSource.ConnectionString) != DatabaseName(_connectionString))
            {
                throw new InvalidOperationException("The API is not using the test database.");
            }

            return dataSource;
        }
    }

    // Cookies are handled by hand so each test decides which token it sends.
    public HttpClient CreateApiClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = false
    });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection", _connectionString);
        builder.UseSetting("Jwt:Issuer", "tests");
        builder.UseSetting("Jwt:Audience", "tests");
        builder.UseSetting("Jwt:SigningKey", "test-only-signing-key-with-32-bytes");
        builder.UseSetting("Auth:AllowedOrigins:0", AllowedOrigin);
        // Never send real notifications from tests, whatever the local settings hold
        builder.UseSetting("Push:Subject", "");
        builder.UseSetting("Push:PublicKey", "");
        builder.UseSetting("Push:PrivateKey", "");
        // Never send telemetry from tests, whatever the local settings hold
        builder.UseSetting("OTEL_EXPORTER_OTLP_ENDPOINT", "");
        builder.UseSetting("Reports:RunKey", ReportRunKey);
        // Never send real emails from tests, whatever the local settings hold
        builder.ConfigureTestServices(services => services.AddSingleton<IReportEmailSender>(Emails));
    }

    private static string ReadConnectionString()
    {
        var connectionString = Environment.GetEnvironmentVariable("INVENTORY_TEST_DB")
            ?? new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.Test.json", optional: true)
                .Build()
                .GetConnectionString("TestDatabase")
            ?? throw new InvalidOperationException("Create appsettings.Test.json from its .example file.");

        // These tests write data: refuse anything that is not clearly a test database.
        if (DatabaseName(connectionString)?.EndsWith("_test") != true && Environment.GetEnvironmentVariable("CI") != "true")
        {
            throw new InvalidOperationException("The test database name must end with '_test'.");
        }

        return connectionString;
    }

    private static string? DatabaseName(string connectionString) =>
        new NpgsqlConnectionStringBuilder(connectionString).Database;
}
