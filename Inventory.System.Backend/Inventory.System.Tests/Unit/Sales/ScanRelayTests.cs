using Inventory.System.Application.Services;

namespace Inventory.System.Tests.Unit.Sales;

public class ScanRelayTests
{
    private readonly ScanRelay _relay = new();

    [Fact]
    public void Publish_WithoutListener_ReturnsFalse()
    {
        Assert.False(_relay.Publish(1, "750"));

        // A late listener must not get an old barcode in another sale
        using var listener = _relay.Listen(1, openedAt: 1);
        Assert.False(listener.Barcodes.TryRead(out _));
    }

    [Fact]
    public void Publish_ReachesOnlyTheSameUser()
    {
        using var own = _relay.Listen(1, openedAt: 1);
        using var other = _relay.Listen(2, openedAt: 1);

        Assert.True(_relay.Publish(1, "750"));

        Assert.True(own.Barcodes.TryRead(out var barcode));
        Assert.Equal("750", barcode);
        Assert.False(other.Barcodes.TryRead(out _));
    }

    [Fact]
    public void Publish_ReachesTheNewestListener_AndThePreviousOneWhenItCloses()
    {
        var first = _relay.Listen(1, openedAt: 1);
        var second = _relay.Listen(1, openedAt: 1);

        Assert.True(_relay.Publish(1, "750"));
        Assert.True(second.Barcodes.TryRead(out _));
        Assert.False(first.Barcodes.TryRead(out _));

        second.Dispose();
        second.Dispose();
        Assert.True(_relay.Publish(1, "751"));
        Assert.True(first.Barcodes.TryRead(out var barcode));
        Assert.Equal("751", barcode);

        first.Dispose();
        Assert.False(_relay.Publish(1, "752"));
    }

    [Fact]
    public void Publish_AfterAnOlderScreenReconnects_StillReachesTheNewestScreen()
    {
        var older = _relay.Listen(1, openedAt: 10);
        using var newest = _relay.Listen(1, openedAt: 20);
        older.Dispose();
        using var reconnected = _relay.Listen(1, openedAt: 10);

        Assert.True(_relay.Publish(1, "750"));

        Assert.True(newest.Barcodes.TryRead(out _));
        Assert.False(reconnected.Barcodes.TryRead(out _));
    }
}
