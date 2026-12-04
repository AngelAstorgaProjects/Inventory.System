using System.ComponentModel.DataAnnotations;
using Inventory.System.Application.Common.Models.NotificationModels;

namespace Inventory.System.Api.Contracts.Notifications;

// Same shape as PushSubscription.toJSON() in the browser; lengths match push_subscriptions
public record PushSubscriptionKeysRequest(
    [Required, MaxLength(200)] string P256dh,
    [Required, MaxLength(100)] string Auth);

public record SavePushSubscriptionRequest(
    [Required, MaxLength(2048)] string Endpoint,
    [Required] PushSubscriptionKeysRequest Keys) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // The API sends requests to this URL: only https, as every browser push service uses
        if (!Uri.TryCreate(Endpoint, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            yield return new ValidationResult("La suscripción no es válida.", [nameof(Endpoint)]);
        }
    }

    public WebPushSubscription ToSubscription() => new(Endpoint, Keys.P256dh, Keys.Auth);
}

public record DeletePushSubscriptionRequest([Required, MaxLength(2048)] string Endpoint);

// Null when the server has no push keys
public record PushPublicKeyResponse(string? PublicKey);
