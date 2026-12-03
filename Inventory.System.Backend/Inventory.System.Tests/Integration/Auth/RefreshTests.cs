using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Inventory.System.Tests.Integration.Infrastructure;

namespace Inventory.System.Tests.Integration.Auth;

public sealed class RefreshTests : IntegrationTest
{
    [Fact]
    public async Task Refresh_RotatesTheToken_AndReturnsTheUser()
    {
        var user = await Database.CreateUserAsync();
        var cookie = await Auth.LoginForCookieAsync(user);

        var response = await Auth.RefreshAsync(cookie);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(user.Id, body.GetProperty("userId").GetInt32());
        var newCookie = response.RefreshCookie();
        Assert.NotEqual(cookie, newCookie);
        Assert.Equal(HttpStatusCode.OK, (await Auth.RefreshAsync(newCookie)).StatusCode);
    }

    [Fact]
    public async Task Refresh_WithARotatedToken_IsRejected_WithoutDeletingTheCookie()
    {
        var cookie = await Auth.LoginForCookieAsync(await Database.CreateUserAsync());
        await Auth.RefreshAsync(cookie);

        var response = await Auth.RefreshAsync(cookie);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        // Deleting it would log out the tab that did rotate successfully.
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Refresh_Simultaneously_OnlyOneSucceeds()
    {
        var cookie = await Auth.LoginForCookieAsync(await Database.CreateUserAsync());

        var responses = await Task.WhenAll(Auth.RefreshAsync(cookie), Auth.RefreshAsync(cookie));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Unauthorized);
    }

    private const string DisableUser = "UPDATE users SET is_active = false WHERE id = $1";

    // created_at moves too, so the session still ends after it started.
    private const string ExpireSession =
        "UPDATE user_sessions SET created_at = now() - interval '13 hours', expires_at = now() - interval '1 hour' WHERE user_id = $1";

    [Theory]
    [InlineData(DisableUser)]
    [InlineData(ExpireSession)]
    public async Task Refresh_WhenTheSessionStopsBeingValidAfterLogin_IsRejected(string invalidate)
    {
        var user = await Database.CreateUserAsync();
        var cookie = await Auth.LoginForCookieAsync(user);
        await Database.ExecuteAsync(invalidate, user.Id);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Auth.RefreshAsync(cookie)).StatusCode);
    }

    [Theory]
    [InlineData(false, ApiFactory.AllowedOrigin)]
    [InlineData(true, "https://evil.example")]
    [InlineData(true, null)]
    public async Task Refresh_FailingTheCsrfCheck_IsForbidden_AndDoesNotRotate(bool csrfHeader, string? origin)
    {
        var cookie = await Auth.LoginForCookieAsync(await Database.CreateUserAsync());

        var response = await Auth.RefreshAsync(cookie, csrfHeader, origin);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Auth.RefreshAsync(cookie)).StatusCode);
    }
}
