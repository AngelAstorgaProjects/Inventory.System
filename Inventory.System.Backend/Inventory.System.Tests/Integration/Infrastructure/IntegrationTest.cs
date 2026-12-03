using Inventory.System.Application.Interfaces.Authentication;
using Inventory.System.Tests.Integration.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.System.Tests.Integration.Infrastructure;

// xUnit builds one instance per test, so every test gets its own API and rate limit counters.
// Do not share the factory between tests: the limits would add up and fail them with 429.
public abstract class IntegrationTest : IAsyncLifetime
{
    private readonly ApiFactory _factory = new();
    protected TestDatabase Database { get; }

    protected AuthClient Auth { get; }

    protected IntegrationTest()
    {
        Database = new TestDatabase(_factory.DataSource, _factory.Services.GetRequiredService<IHashService>());
        Auth = new AuthClient(_factory.CreateApiClient());
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await Database.CleanUpAsync();
        await _factory.DisposeAsync();
    }
}
