namespace Inventory.System.Application.Common.Models.NotificationModels;

// Url is the page the notification opens when tapped
public record PushNotification(string Title, string Body, string Url);
