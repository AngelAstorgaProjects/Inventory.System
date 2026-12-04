using System.Net;
using System.Text.Json;
using Inventory.System.Application.Common.Models.NotificationModels;
using Inventory.System.Application.Interfaces.Notifications;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Infrastructure.Options;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Inventory.System.Infrastructure.Services;

public class WebPushNotifier : IPushNotifier
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly IPushSubscriptionRepository _subscriptionRepository;
    private readonly PushOptions _options;
    private readonly ILogger<WebPushNotifier> _logger;

    public WebPushNotifier(
        HttpClient httpClient,
        IPushSubscriptionRepository subscriptionRepository,
        IOptions<PushOptions> options,
        ILogger<WebPushNotifier> logger)
    {
        _httpClient = httpClient;
        _subscriptionRepository = subscriptionRepository;
        _options = options.Value;
        _logger = logger;
    }

    public string? PublicKey => _options.IsConfigured ? _options.PublicKey : null;

    public async Task NotifyAdministratorsAsync(PushNotification notification)
    {
        if (!_options.IsConfigured)
        {
            _logger.LogDebug("Push is not configured: notification \"{Title}\" not sent", notification.Title);
            return;
        }

        try
        {
            var subscriptions = await _subscriptionRepository.GetAdministratorSubscriptionsAsync();
            var client = new PushServiceClient(_httpClient)
            {
                DefaultAuthentication = new VapidAuthentication(_options.PublicKey, _options.PrivateKey) { Subject = _options.Subject }
            };
            var content = JsonSerializer.Serialize(notification, Web);

            foreach (var subscription in subscriptions)
            {
                await SendAsync(client, subscription, content);
            }

            _logger.LogInformation("Notification \"{Title}\" sent to {Count} subscriptions", notification.Title, subscriptions.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Notification \"{Title}\" could not be sent", notification.Title);
        }
    }

    private async Task SendAsync(PushServiceClient client, WebPushSubscription subscription, string content)
    {
        var target = new PushSubscription { Endpoint = subscription.Endpoint };
        target.SetKey(PushEncryptionKeyName.P256DH, subscription.P256dh);
        target.SetKey(PushEncryptionKeyName.Auth, subscription.Auth);

        try
        {
            await client.RequestPushMessageDeliveryAsync(target, new PushMessage(content) { Urgency = PushMessageUrgency.High });
        }
        catch (PushServiceClientException ex) when (ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
        {
            // The browser unsubscribed or the subscription expired: it will never accept messages again
            await _subscriptionRepository.DeletePushSubscriptionAsync(subscription.Endpoint, null);
            _logger.LogInformation("Expired push subscription removed");
        }
        catch (Exception ex)
        {
            // One failing browser must not keep the others from being notified; the endpoint is not logged, it works as a credential
            _logger.LogWarning(ex, "Push message not delivered to one subscription");
        }
    }
}
