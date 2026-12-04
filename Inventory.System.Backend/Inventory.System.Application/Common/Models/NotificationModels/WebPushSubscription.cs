namespace Inventory.System.Application.Common.Models.NotificationModels;

// What a browser gives when it accepts notifications: where to send them and the keys to encrypt them
public record WebPushSubscription(string Endpoint, string P256dh, string Auth);
