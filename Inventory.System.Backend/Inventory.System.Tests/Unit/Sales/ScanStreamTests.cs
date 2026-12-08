using Inventory.System.Api.Streaming;
using Inventory.System.Application.Services;

namespace Inventory.System.Tests.Unit.Sales;

public class ScanStreamTests
{
    private static readonly TimeSpan Long = TimeSpan.FromMinutes(1);
    private readonly ScanRelay _relay = new();

    [Fact]
    public async Task Stream_StartsWithReady_AndEndsWhenItsLifetimeEnds()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var events = new List<string>();

        await foreach (var item in ScanStream.ReadAsync(_relay, 1, 5, TimeSpan.FromMilliseconds(100), Long, limit.Token))
        {
            events.Add(item.EventType);
        }

        Assert.Equal(["ready"], events);
        Assert.False(limit.IsCancellationRequested);
        Assert.False(_relay.Publish(1, "750"));
    }

    [Fact]
    public async Task Stream_SendsPings_WhileNothingIsScanned()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using var events = ScanStream
            .ReadAsync(_relay, 1, 5, Long, TimeSpan.FromMilliseconds(20), limit.Token)
            .GetAsyncEnumerator(limit.Token);

        Assert.True(await events.MoveNextAsync());
        Assert.Equal(("ready", "5"), (events.Current.EventType, events.Current.Data));
        Assert.True(await events.MoveNextAsync());
        Assert.Equal("ping", events.Current.EventType);

        Assert.True(_relay.Publish(1, "750"));
        Assert.True(await events.MoveNextAsync());
        Assert.Equal(("scan", "750"), (events.Current.EventType, events.Current.Data));
    }
}
