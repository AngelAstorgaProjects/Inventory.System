using Inventory.System.Application.Common.Models.NotificationModels;

namespace Inventory.System.Application.Interfaces.Notifications;

public interface IPushNotifier
{
    // Null when push is not configured; the frontend then offers no notifications
    string? PublicKey { get; }

    // Best effort: it never throws, so a failed notification never fails the operation that sent it
    Task NotifyAdministratorsAsync(PushNotification notification);
}
