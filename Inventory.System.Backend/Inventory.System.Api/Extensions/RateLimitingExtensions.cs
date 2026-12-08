using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Inventory.System.Api.Options;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Inventory.System.Api.Extensions;

public static class RateLimitingExtensions
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);
    public static IServiceCollection AddRateLimiterExtension(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("login", context => SlidingWindow(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", permitLimit: 5));
            options.AddPolicy("refresh", context => SlidingWindow(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", permitLimit: 10));
            options.AddPolicy("report-run", context => SlidingWindow(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", permitLimit: 10));

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var policy = context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;
                if (policy == "refresh")
                {
                    var cookieName = context.RequestServices.GetRequiredService<IOptions<RefreshCookieOptions>>().Value.Name;
                    var token = context.Request.Cookies[cookieName];
                    if (!string.IsNullOrEmpty(token))
                    {
                        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
                        return SlidingWindow("token:" + tokenHash, permitLimit: 5);
                    }
                }

                var userId = context.User.FindFirst("sub")?.Value;
                return userId is null
                    ? RateLimitPartition.GetNoLimiter("anonymous")
                    : SlidingWindow("user:" + userId, permitLimit: 300);
            });

            options.OnRejected = (context, _) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = ((int)Window.TotalSeconds).ToString();
                return ValueTask.CompletedTask;
            };
        });
        return services;
    }
    private static RateLimitPartition<string> SlidingWindow(string key, int permitLimit) =>
        RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = Window,
            SegmentsPerWindow = 6,
            QueueLimit = 0
        });
}
