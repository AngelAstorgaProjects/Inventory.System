using Inventory.System.Api.Contracts.Notifications;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.System.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    // NameClaimType is "sub", which holds the user id (Program.cs)
    private int CurrentUserId => int.Parse(User.Identity!.Name!);

    // Only administrators get notifications (sold-out products)
    [HttpGet("public-key")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public IActionResult GetPublicKey() => Ok(new PushPublicKeyResponse(_notificationService.PublicKey));

    [HttpPost("subscriptions")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> Subscribe([FromBody] SavePushSubscriptionRequest request)
    {
        await _notificationService.SubscribeAsync(request.ToSubscription(), CurrentUserId);
        return NoContent();
    }

    // Any role, on sign out: removes only the caller's own subscription
    [HttpDelete("subscriptions")]
    public async Task<IActionResult> Unsubscribe([FromBody] DeletePushSubscriptionRequest request)
    {
        await _notificationService.UnsubscribeAsync(request.Endpoint, CurrentUserId);
        return NoContent();
    }
}
