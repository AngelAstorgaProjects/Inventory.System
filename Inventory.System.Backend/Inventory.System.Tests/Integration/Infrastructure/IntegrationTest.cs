using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Inventory.System.Application.Interfaces.Authentication;
using Inventory.System.Domain.Enums;
using Inventory.System.Tests.Integration.Auth;
using Inventory.System.Tests.Unit.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.System.Tests.Integration.Infrastructure;

// xUnit builds one instance per test, so every test gets its own API and rate limit counters.
// Do not share the factory between tests: the limits would add up and fail them with 429.
public abstract class IntegrationTest : IAsyncLifetime
{
    private readonly ApiFactory _factory = new();
    protected TestDatabase Database { get; }

    protected AuthClient Auth { get; }

    protected FakeReportEmailSender Emails => _factory.Emails;

    protected IntegrationTest()
    {
        Database = new TestDatabase(_factory.DataSource, _factory.Services.GetRequiredService<IHashService>());
        Auth = new AuthClient(_factory.CreateApiClient());
    }

    protected async Task<HttpClient> AdminClientAsync() =>
        await SignedInClientAsync(await Database.CreateUserAsync(role: UserRole.Administrator));

    protected async Task<HttpClient> ClerkClientAsync() =>
        await SignedInClientAsync(await Database.CreateUserAsync(role: UserRole.Clerk));

    // A client that sends the user's access token, as the frontend does after login.
    protected async Task<HttpClient> SignedInClientAsync(TestUser user)
    {
        var login = await Auth.LoginAsync(user.Username, user.Password);
        login.EnsureSuccessStatusCode();
        var body = await login.Content.ReadFromJsonAsync<JsonElement>();

        var client = _factory.CreateApiClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return client;
    }

    protected HttpClient AnonymousClient() => _factory.CreateApiClient();

    public virtual Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await Database.CleanUpAsync();
        await _factory.DisposeAsync();
    }
}
