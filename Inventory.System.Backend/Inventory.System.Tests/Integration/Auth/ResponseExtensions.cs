using System.Net.Http.Json;
using System.Text.Json;

namespace Inventory.System.Tests.Integration.Auth;

public static class ResponseExtensions
{
    // "refresh_token=<value>", ready to be sent back in the Cookie header.
    public static string RefreshCookie(this HttpResponseMessage response) =>
        response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("refresh_token=")).Split(';')[0];

    // Everything the client can use to tell two rejections apart (traceId is unique per request).
    public static async Task<string> DescribeAsync(this HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, JsonElement>>();
        body!.Remove("traceId");
        return $"{(int)response.StatusCode} {JsonSerializer.Serialize(body)}";
    }
}
