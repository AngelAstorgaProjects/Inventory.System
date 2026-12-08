using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Inventory.System.Application.Interfaces.Services;

namespace Inventory.System.Api.Streaming;

public static class ScanStream
{
    // "ready" once it listens, "scan" with each barcode and "ping" while nothing is scanned, so a dead connection is noticed.
    // Ends without an error when its lifetime ends, the client leaves or the API stops.
    public static async IAsyncEnumerable<SseItem<string>> ReadAsync(
        IScanRelay relay, int userId, TimeSpan lifetime, TimeSpan pingEvery, [EnumeratorCancellation] CancellationToken ct)
    {
        using var listener = relay.Listen(userId);
        using var end = CancellationTokenSource.CreateLinkedTokenSource(ct);
        end.CancelAfter(lifetime);

        yield return new SseItem<string>("", "ready");
        while (!end.IsCancellationRequested)
        {
            if (await HasBarcodeAsync(listener.Barcodes, pingEvery, end.Token))
            {
                while (listener.Barcodes.TryRead(out var barcode))
                {
                    yield return new SseItem<string>(barcode, "scan");
                }
            }
            else if (!end.IsCancellationRequested)
            {
                yield return new SseItem<string>("", "ping");
            }
        }
    }

    private static async Task<bool> HasBarcodeAsync(ChannelReader<string> barcodes, TimeSpan pingEvery, CancellationToken end)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(end);
        timeout.CancelAfter(pingEvery);
        try
        {
            return await barcodes.WaitToReadAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
