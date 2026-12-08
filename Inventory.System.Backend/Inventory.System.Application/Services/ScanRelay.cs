using System.Threading.Channels;
using Inventory.System.Application.Common.Models.SaleModels;
using Inventory.System.Application.Interfaces.Services;

namespace Inventory.System.Application.Services;

// shortcut: listeners live in this process, use LISTEN/NOTIFY when the API has more than one instance
public class ScanRelay : IScanRelay
{
    private readonly Lock _lock = new();
    // Ordered by when their screens opened: the newest one is the last
    private readonly Dictionary<int, List<(long OpenedAt, Channel<string> Channel)>> _listeners = [];

    public ScanListener Listen(int userId, long openedAt)
    {
        var channel = Channel.CreateUnbounded<string>();
        lock (_lock)
        {
            if (!_listeners.TryGetValue(userId, out var listeners))
            {
                _listeners[userId] = listeners = [];
            }

            listeners.Insert(listeners.FindLastIndex(listener => listener.OpenedAt <= openedAt) + 1, (openedAt, channel));
        }

        return new ScanListener(channel.Reader, () => Close(userId, channel));
    }

    public bool Publish(int userId, string barcode)
    {
        lock (_lock)
        {
            // Only the newest one: two open tabs must not add the product twice
            return _listeners.TryGetValue(userId, out var listeners) && listeners[^1].Channel.Writer.TryWrite(barcode);
        }
    }

    private void Close(int userId, Channel<string> channel)
    {
        lock (_lock)
        {
            if (_listeners.TryGetValue(userId, out var listeners)
                && listeners.RemoveAll(listener => listener.Channel == channel) > 0
                && listeners.Count == 0)
            {
                _listeners.Remove(userId);
            }
        }
    }
}
