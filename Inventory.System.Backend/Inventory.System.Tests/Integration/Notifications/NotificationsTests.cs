using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Inventory.System.Domain.Enums;
using Inventory.System.Tests.Integration.Infrastructure;

namespace Inventory.System.Tests.Integration.Notifications;

public sealed class NotificationsTests : IntegrationTest
{
    private static object Subscription(string endpoint) => new { endpoint, keys = new { p256dh = "BKey", auth = "auth" } };

    private async Task<long> SubscriptionCount(string endpoint, int userId) =>
        (long)(await Database.ScalarAsync("SELECT COUNT(*) FROM push_subscriptions WHERE endpoint = $1 AND user_id = $2", endpoint, userId))!;

    private static string NewEndpoint() => $"https://push.example.com/{Guid.NewGuid():N}";

    [Fact]
    public async Task PublicKey_WithoutPushKeys_IsNull()
    {
        var admin = await AdminClientAsync();

        var body = await admin.GetFromJsonAsync<JsonElement>("/api/notifications/public-key");

        Assert.Equal(JsonValueKind.Null, body.GetProperty("publicKey").ValueKind);
    }

    [Fact]
    public async Task Subscribe_Twice_KeepsOneRow_OwnedByTheLastAdministrator()
    {
        var first = await Database.CreateUserAsync(role: UserRole.Administrator);
        var second = await Database.CreateUserAsync(role: UserRole.Administrator);
        var endpoint = NewEndpoint();

        var responses = new[]
        {
            await (await SignedInClientAsync(first)).PostAsJsonAsync("/api/notifications/subscriptions", Subscription(endpoint)),
            await (await SignedInClientAsync(second)).PostAsJsonAsync("/api/notifications/subscriptions", Subscription(endpoint))
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NoContent, response.StatusCode));
        Assert.Equal((0, 1), (await SubscriptionCount(endpoint, first.Id), await SubscriptionCount(endpoint, second.Id)));
    }

    [Fact]
    public async Task Unsubscribe_RemovesOnlyTheCallersOwnSubscription()
    {
        var owner = await Database.CreateUserAsync(role: UserRole.Administrator);
        var ownerClient = await SignedInClientAsync(owner);
        var endpoint = NewEndpoint();
        await ownerClient.PostAsJsonAsync("/api/notifications/subscriptions", Subscription(endpoint));
        var clerk = await ClerkClientAsync();

        var foreign = await clerk.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/notifications/subscriptions")
            { Content = JsonContent.Create(new { endpoint }) });
        Assert.Equal(HttpStatusCode.NoContent, foreign.StatusCode);
        Assert.Equal(1, await SubscriptionCount(endpoint, owner.Id));

        await ownerClient.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/notifications/subscriptions")
            { Content = JsonContent.Create(new { endpoint }) });
        Assert.Equal(0, await SubscriptionCount(endpoint, owner.Id));
    }

    [Theory]
    [InlineData("http://push.example.com/a")]
    [InlineData("not a url")]
    [InlineData("")]
    public async Task Subscribe_WithAnInvalidEndpoint_Returns400(string endpoint)
    {
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/notifications/subscriptions", Subscription(endpoint));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Subscribe_WithoutKeys_Returns400()
    {
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/notifications/subscriptions", new { endpoint = NewEndpoint() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SubscribeAndPublicKey_AsClerk_Return403()
    {
        var clerk = await ClerkClientAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await clerk.GetAsync("/api/notifications/public-key")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await clerk.PostAsJsonAsync("/api/notifications/subscriptions", Subscription(NewEndpoint()))).StatusCode);
    }
}
