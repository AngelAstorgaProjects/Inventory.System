using System.Net;
using System.Security.Cryptography;
using Inventory.System.Application.Common.Models.NotificationModels;
using Inventory.System.Infrastructure.Options;
using Inventory.System.Infrastructure.Services;
using Inventory.System.Tests.Unit.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Inventory.System.Tests.Unit.Notifications;

public sealed class WebPushNotifierTests
{
    private static readonly PushNotification Notification = new("Producto agotado", "Agua se quedó sin existencias.", "/productos");

    private readonly FakePushSubscriptionRepository _subscriptions = new();
    private readonly List<HttpRequestMessage> _requests = [];

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    // A real P-256 key pair, as the browser and the server have
    private static (string Public, string Private) KeyPair()
    {
        using var key = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var parameters = key.ExportParameters(true);
        return (Base64Url([0x04, .. parameters.Q.X!, .. parameters.Q.Y!]), Base64Url(parameters.D!));
    }

    private WebPushSubscription AddSubscription(string endpoint)
    {
        var subscription = new WebPushSubscription(endpoint, KeyPair().Public, Base64Url(RandomNumberGenerator.GetBytes(16)));
        _subscriptions.Subscriptions.Add(subscription);
        return subscription;
    }

    private WebPushNotifier Notifier(Func<HttpRequestMessage, HttpStatusCode> answer, bool configured = true)
    {
        var (publicKey, privateKey) = KeyPair();
        var options = configured ? new PushOptions { Subject = "mailto:test@example.com", PublicKey = publicKey, PrivateKey = privateKey } : new PushOptions();
        var client = new HttpClient(new Handler(request =>
        {
            _requests.Add(request);
            return answer(request);
        }));
        return new WebPushNotifier(client, _subscriptions, Microsoft.Extensions.Options.Options.Create(options), NullLogger<WebPushNotifier>.Instance);
    }

    [Fact]
    public async Task Notify_SendsOneEncryptedMessageToEachSubscription()
    {
        AddSubscription("https://push.example.com/a");
        AddSubscription("https://push.example.com/b");

        await Notifier(_ => HttpStatusCode.Created).NotifyAdministratorsAsync(Notification);

        Assert.Equal(["https://push.example.com/a", "https://push.example.com/b"], _requests.Select(r => r.RequestUri!.ToString()));
        Assert.All(_requests, request => Assert.StartsWith("vapid", request.Headers.Authorization!.Scheme, StringComparison.OrdinalIgnoreCase));
        Assert.Empty(_subscriptions.Deleted);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Gone)]
    public async Task Notify_RemovesAnExpiredSubscription_AndKeepsSendingToTheRest(HttpStatusCode expired)
    {
        AddSubscription("https://push.example.com/old");
        AddSubscription("https://push.example.com/new");

        await Notifier(request => request.RequestUri!.AbsolutePath == "/old" ? expired : HttpStatusCode.Created)
            .NotifyAdministratorsAsync(Notification);

        Assert.Equal(2, _requests.Count);
        Assert.Equal([("https://push.example.com/old", (int?)null)], _subscriptions.Deleted);
    }

    [Fact]
    public async Task Notify_WhenThePushServiceFails_DoesNotThrow_NorRemoveTheSubscription()
    {
        AddSubscription("https://push.example.com/a");

        await Notifier(_ => HttpStatusCode.InternalServerError).NotifyAdministratorsAsync(Notification);

        Assert.Empty(_subscriptions.Deleted);
    }

    [Fact]
    public async Task Notify_WithoutKeys_SendsNothing_AndHasNoPublicKey()
    {
        AddSubscription("https://push.example.com/a");
        var notifier = Notifier(_ => HttpStatusCode.Created, configured: false);

        await notifier.NotifyAdministratorsAsync(Notification);

        Assert.Empty(_requests);
        Assert.Null(notifier.PublicKey);
    }

    private sealed class Handler(Func<HttpRequestMessage, HttpStatusCode> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(answer(request)));
    }
}
