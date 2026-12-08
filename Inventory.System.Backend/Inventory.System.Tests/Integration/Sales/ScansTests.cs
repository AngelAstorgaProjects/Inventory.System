using System.Net;
using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Text.Json;
using Inventory.System.Domain.Enums;
using Inventory.System.Tests.Integration.Infrastructure;
using Microsoft.AspNetCore.Hosting;

namespace Inventory.System.Tests.Integration.Sales;

public sealed class ScansTests : IntegrationTest
{
    private const string Url = "/api/sales/scans";
    private readonly CancellationTokenSource _limit = new(TimeSpan.FromSeconds(30));

    // Returns once the API said it is listening
    private async Task<IAsyncEnumerator<SseItem<string>>> ListenAsync(HttpClient client, string? openedAt = null)
    {
        var response = await client.GetAsync(openedAt is null ? Url : $"{Url}?openedAt={openedAt}", HttpCompletionOption.ResponseHeadersRead, _limit.Token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);

        var events = SseParser.Create(await response.Content.ReadAsStreamAsync(_limit.Token))
            .EnumerateAsync(_limit.Token).GetAsyncEnumerator(_limit.Token);
        Assert.True(await events.MoveNextAsync());
        Assert.Equal("ready", events.Current.EventType);
        return events;
    }

    private static Task<HttpResponseMessage> PublishAsync(HttpClient client, string barcode) =>
        client.PostAsJsonAsync(Url, new { barcode });

    [Fact]
    public async Task Scans_ReachTheListenerOfTheSameUser()
    {
        // Two sessions of one clerk, as in the computer and the phone
        var user = await Database.CreateUserAsync(role: UserRole.Clerk);
        var computer = await SignedInClientAsync(user);
        var phone = await SignedInClientAsync(user);
        await using var events = await ListenAsync(computer);

        var response = await PublishAsync(phone, "7501055300075");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.True(await events.MoveNextAsync());
        Assert.Equal(("scan", "7501055300075"), (events.Current.EventType, events.Current.Data));
    }

    [Fact]
    public async Task Scans_AfterAnOlderScreenReconnects_StillReachTheNewestScreen()
    {
        var client = await ClerkClientAsync();
        await using var older = await ListenAsync(client);
        await using var newest = await ListenAsync(client);
        await using var reconnected = await ListenAsync(client, older.Current.Data);

        Assert.Equal(HttpStatusCode.NoContent, (await PublishAsync(client, "750")).StatusCode);

        Assert.True(await newest.MoveNextAsync());
        Assert.Equal(("scan", "750"), (newest.Current.EventType, newest.Current.Data));
    }

    [Fact]
    public async Task Scans_OfAnotherUser_Return409()
    {
        await using var events = await ListenAsync(await ClerkClientAsync());

        var response = await PublishAsync(await ClerkClientAsync(), "7501055300075");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("sale.no_scan_listener", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Scans_WithoutSession_Return401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await AnonymousClient().GetAsync(Url)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await PublishAsync(AnonymousClient(), "750")).StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public async Task Scans_WithAnInvalidBarcode_Return400(int length)
    {
        var response = await PublishAsync(await ClerkClientAsync(), new string('7', length));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // The computer may listen from another origin, when the proxy of the host holds the events (ADR-029)
    [Theory]
    [InlineData("GET", ApiFactory.AllowedOrigin, true)]
    [InlineData("GET", "https://other.example", false)]
    [InlineData("POST", ApiFactory.AllowedOrigin, false)]
    public async Task Scans_FromAnotherOrigin_OnlyTheFrontendCanListen(string method, string origin, bool allowed)
    {
        // As in production, where no other endpoint has CORS
        await using var factory = new ApiFactory();
        await using var production = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        var request = new HttpRequestMessage(HttpMethod.Options, "https://localhost" + Url);
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", method);
        request.Headers.Add("Access-Control-Request-Headers", "authorization");

        var response = await production.CreateClient().SendAsync(request);

        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
    }
}
