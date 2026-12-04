using System.Net;
using Inventory.System.Tests.Integration.Infrastructure;

namespace Inventory.System.Tests.Integration.Auth;

// Each test has its own API, so the counters start at zero. The limits mirror RateLimitingExtensions.
public sealed class RateLimitTests : IntegrationTest
{
    [Fact]
    public Task Login_OverTheLimitPerIp_Returns429() =>
        AssertLimitAsync(permitLimit: 5, _ => Auth.LoginAsync("nobody", "wrong-password"));

    [Fact]
    public Task Refresh_OverTheLimitPerToken_Returns429() =>
        AssertLimitAsync(permitLimit: 5, _ => Auth.RefreshAsync("refresh_token=same-token"));

    // A different token each time, otherwise the per token limit would trigger first.
    [Fact]
    public Task Refresh_OverTheLimitPerIp_Returns429() =>
        AssertLimitAsync(permitLimit: 10, attempt => Auth.RefreshAsync($"refresh_token=token-{attempt}"));

    private static async Task AssertLimitAsync(int permitLimit, Func<int, Task<HttpResponseMessage>> send)
    {
        for (var attempt = 1; attempt <= permitLimit; attempt++)
        {
            Assert.NotEqual(HttpStatusCode.TooManyRequests, (await send(attempt)).StatusCode);
        }

        var rejected = await send(permitLimit + 1);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.True(rejected.Headers.RetryAfter?.Delta > TimeSpan.Zero);
    }
}
