using Inventory.System.Application.Common.Models.NotificationModels;

namespace Inventory.System.Application.Interfaces.Services;

public interface INotificationService
{
    string? PublicKey { get; }

    Task SubscribeAsync(WebPushSubscription subscription, int currentUserId);

    Task UnsubscribeAsync(string endpoint, int currentUserId);
}
