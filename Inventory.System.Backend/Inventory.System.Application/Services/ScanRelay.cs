using System.Threading.Channels;
using Inventory.System.Application.Common.Models.SaleModels;
using Inventory.System.Application.Interfaces.Services;

namespace Inventory.System.Application.Services;

// shortcut: listeners live in this process, use LISTEN/NOTIFY when the API has more than one instance
public class ScanRelay : IScanRelay
{
    private readonly Lock _lock = new();
    // The newest listener of each user is the last one
    private readonly Dictionary<int, List<Channel<string>>> _listeners = [];

    public ScanListener Listen(int userId)
    {
        var channel = Channel.CreateUnbounded<string>();
        lock (_lock)
        {
            if (!_listeners.TryGetValue(userId, out var channels))
            {
                _listeners[userId] = channels = [];
            }

            channels.Add(channel);
        }

        return new ScanListener(channel.Reader, () => Close(userId, channel));
    }

    public bool Publish(int userId, string barcode)
    {
        lock (_lock)
        {
            // Only the newest one: two open tabs must not add the product twice
            return _listeners.TryGetValue(userId, out var channels) && channels[^1].Writer.TryWrite(barcode);
        }
    }

    private void Close(int userId, Channel<string> channel)
    {
        lock (_lock)
        {
            if (_listeners.TryGetValue(userId, out var channels) && channels.Remove(channel) && channels.Count == 0)
            {
                _listeners.Remove(userId);
            }
        }
    }
}
