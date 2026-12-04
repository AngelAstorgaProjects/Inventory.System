using Inventory.System.Application.Common.Models.NotificationModels;
using Inventory.System.Application.Interfaces.Notifications;

namespace Inventory.System.Tests.Unit.Fakes;

public sealed class FakePushNotifier : IPushNotifier
{
    public List<PushNotification> Sent { get; } = [];

    public string? PublicKey { get; set; }

    public Task NotifyAdministratorsAsync(PushNotification notification)
    {
        Sent.Add(notification);
        return Task.CompletedTask;
    }
}
