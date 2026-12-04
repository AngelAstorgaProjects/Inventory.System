using System.Net;
using Inventory.System.Tests.Integration.Infrastructure;

namespace Inventory.System.Tests.Integration.Auth;

public sealed class LogoutTests : IntegrationTest
{
    [Fact]
    public async Task Logout_RevokesOnlyTheCurrentSession()
    {
        var user = await Database.CreateUserAsync();
        var current = await Auth.LoginForCookieAsync(user);
        var other = await Auth.LoginForCookieAsync(user);

        var response = await Auth.LogoutAsync(current);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.StartsWith("refresh_token=;", Assert.Single(response.Headers.GetValues("Set-Cookie")));
        Assert.Equal(1L, await Database.ScalarAsync(
            "SELECT count(*) FROM user_sessions WHERE user_id = $1 AND revoked_at IS NOT NULL", user.Id));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Auth.RefreshAsync(current)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Auth.RefreshAsync(other)).StatusCode);
    }
}
