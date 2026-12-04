using Inventory.System.Application.Common.Models.NotificationModels;
using Inventory.System.Application.Interfaces.Persistence;

namespace Inventory.System.Tests.Unit.Fakes;

public sealed class FakePushSubscriptionRepository : IPushSubscriptionRepository
{
    public List<WebPushSubscription> Subscriptions { get; } = [];
    public List<(string Endpoint, int? UserId)> Deleted { get; } = [];

    public Task SavePushSubscriptionAsync(int userId, WebPushSubscription subscription)
    {
        Subscriptions.Add(subscription);
        return Task.CompletedTask;
    }

    public Task DeletePushSubscriptionAsync(string endpoint, int? userId)
    {
        Deleted.Add((endpoint, userId));
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<WebPushSubscription>> GetAdministratorSubscriptionsAsync() =>
        Task.FromResult<IReadOnlyList<WebPushSubscription>>(Subscriptions);
}
