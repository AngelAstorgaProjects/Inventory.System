using Inventory.System.Application.Common.Models.NotificationModels;
using Inventory.System.Application.Interfaces.Persistence;
using Npgsql;

namespace Inventory.System.Infrastructure.Persistence.Repositories;

public class PushSubscriptionRepository : IPushSubscriptionRepository
{
    private readonly DbSession _dbSession;

    public PushSubscriptionRepository(DbSession dbSession)
    {
        _dbSession = dbSession;
    }

    public async Task SavePushSubscriptionAsync(int userId, WebPushSubscription subscription)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT save_push_subscription(@user_id, @endpoint, @p256dh, @auth)", connection);
        command.Parameters.AddWithValue("user_id", userId);
        command.Parameters.AddWithValue("endpoint", subscription.Endpoint);
        command.Parameters.AddWithValue("p256dh", subscription.P256dh);
        command.Parameters.AddWithValue("auth", subscription.Auth);
        await command.ExecuteNonQueryAsync();
    }

    public async Task DeletePushSubscriptionAsync(string endpoint, int? userId)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT delete_push_subscription(@endpoint, @user_id)", connection);
        command.Parameters.AddWithValue("endpoint", endpoint);
        command.Parameters.Add(new NpgsqlParameter<int?>("user_id", userId));
        await command.ExecuteNonQueryAsync();
    }

    public async Task<IReadOnlyList<WebPushSubscription>> GetAdministratorSubscriptionsAsync()
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT * FROM get_admin_push_subscriptions()", connection);
        await using var reader = await command.ExecuteReaderAsync();

        var subscriptions = new List<WebPushSubscription>();
        while (await reader.ReadAsync())
        {
            subscriptions.Add(new WebPushSubscription(
                reader.GetString(reader.GetOrdinal("endpoint")),
                reader.GetString(reader.GetOrdinal("p256dh")),
                reader.GetString(reader.GetOrdinal("auth"))
            ));
        }

        return subscriptions;
    }
}
