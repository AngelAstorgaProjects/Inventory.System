using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Inventory.System.Tests.Integration.Infrastructure;

namespace Inventory.System.Tests.Integration.Auth;

public sealed class LoginTests : IntegrationTest
{
    [Fact]
    public async Task Login_WithValidCredentials_ReturnsUserAndSecureCookie_AndStoresOnlyTheHash()
    {
        var user = await Database.CreateUserAsync();

        var response = await Auth.LoginAsync(user.Username, user.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(body.GetProperty("accessToken").GetString()!);
        Assert.Equal(user.Id, body.GetProperty("userId").GetInt32());
        Assert.Equal("Clerk", body.GetProperty("role").GetString());

        var setCookie = Assert.Single(response.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.Contains("httponly", setCookie);
        Assert.Contains("secure", setCookie);
        Assert.Contains("samesite=strict", setCookie);

        var stored = (string)(await Database.ScalarAsync("SELECT refresh_token_hash FROM user_sessions WHERE user_id = $1", user.Id))!;
        Assert.NotEqual(Uri.UnescapeDataString(response.RefreshCookie().Split('=', 2)[1]), stored);
    }

    [Fact]
    public async Task Login_Rejections_AreIndistinguishable()
    {
        var active = await Database.CreateUserAsync();
        var disabled = await Database.CreateUserAsync(isActive: false);

        var wrongPassword = await Auth.LoginAsync(active.Username, "wrong-password");
        var unknownUser = await Auth.LoginAsync("nobody-" + Guid.NewGuid().ToString("N"), active.Password);
        var disabledUser = await Auth.LoginAsync(disabled.Username, disabled.Password);

        var expected = await wrongPassword.DescribeAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(expected, await unknownUser.DescribeAsync());
        Assert.Equal(expected, await disabledUser.DescribeAsync());
    }
}
