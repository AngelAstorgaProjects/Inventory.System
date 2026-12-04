using Inventory.System.Application.Common.Models.NotificationModels;

namespace Inventory.System.Application.Interfaces.Persistence;

public interface IPushSubscriptionRepository
{
    Task SavePushSubscriptionAsync(int userId, WebPushSubscription subscription);

    // userId null removes it whoever owns it (an expired subscription)
    Task DeletePushSubscriptionAsync(string endpoint, int? userId);

    Task<IReadOnlyList<WebPushSubscription>> GetAdministratorSubscriptionsAsync();
}
