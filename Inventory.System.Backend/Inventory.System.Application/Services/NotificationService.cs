using Inventory.System.Application.Common.Models.NotificationModels;
using Inventory.System.Application.Interfaces.Notifications;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Application.Interfaces.Services;

namespace Inventory.System.Application.Services;

public class NotificationService : INotificationService
{
    private readonly IPushSubscriptionRepository _subscriptionRepository;
    private readonly IPushNotifier _pushNotifier;

    public NotificationService(IPushSubscriptionRepository subscriptionRepository, IPushNotifier pushNotifier)
    {
        _subscriptionRepository = subscriptionRepository;
        _pushNotifier = pushNotifier;
    }

    public string? PublicKey => _pushNotifier.PublicKey;

    public Task SubscribeAsync(WebPushSubscription subscription, int currentUserId) =>
        _subscriptionRepository.SavePushSubscriptionAsync(currentUserId, subscription);

    public Task UnsubscribeAsync(string endpoint, int currentUserId) =>
        _subscriptionRepository.DeletePushSubscriptionAsync(endpoint, currentUserId);
}
