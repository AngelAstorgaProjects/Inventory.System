using System.Net.Http.Json;
using Inventory.System.Tests.Integration.Infrastructure;

namespace Inventory.System.Tests.Integration.Auth;

public sealed class AuthClient(HttpClient client)
{
    public Task<HttpResponseMessage> LoginAsync(string username, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { username, password });

    public async Task<string> LoginForCookieAsync(TestUser user) =>
        (await LoginAsync(user.Username, user.Password)).RefreshCookie();

    public Task<HttpResponseMessage> RefreshAsync(string cookie, bool csrfHeader = true, string? origin = ApiFactory.AllowedOrigin) =>
        PostWithCookieAsync("/api/auth/refresh", cookie, csrfHeader, origin);

    public Task<HttpResponseMessage> LogoutAsync(string cookie) =>
        PostWithCookieAsync("/api/auth/logout", cookie, csrfHeader: false, origin: null);

    private Task<HttpResponseMessage> PostWithCookieAsync(string path, string cookie, bool csrfHeader, string? origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Add("Cookie", cookie);
        if (csrfHeader) request.Headers.Add("X-CSRF-Protection", "1");
        if (origin is not null) request.Headers.Add("Origin", origin);
        return client.SendAsync(request);
    }
}
