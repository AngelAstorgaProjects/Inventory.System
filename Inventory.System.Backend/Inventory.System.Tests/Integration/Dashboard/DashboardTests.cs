using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Inventory.System.Domain.Enums;
using Inventory.System.Tests.Integration.Infrastructure;

namespace Inventory.System.Tests.Integration.Dashboard;

// The summary counts every sale and product in the database, so these tests do not run at the same time as others.
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class DashboardCollection
{
    public const string Name = "Dashboard";
}

[Collection(DashboardCollection.Name)]
public sealed class DashboardTests : IntegrationTest
{
    private const string Url = "/api/dashboard?timeZone=";

    private static async Task<JsonElement> SummaryAsync(HttpClient client, string timeZone = "America/Mexico_City") =>
        await client.GetFromJsonAsync<JsonElement>(Url + Uri.EscapeDataString(timeZone));

    private static (long Count, decimal Amount)[] DaysOf(JsonElement summary) =>
        [.. summary.GetProperty("days").EnumerateArray()
            .Select(day => (day.GetProperty("salesCount").GetInt64(), day.GetProperty("amount").GetDecimal()))];

    // Interrupted runs leave products behind, and they would take the places of the list
    private Task DeactivateLeftoverProductsAsync() => Database.ExecuteAsync("UPDATE products SET is_active = FALSE WHERE is_active");

    // Kiritimati and Pago Pago are 25 hours apart: they are never on the same day
    [Theory]
    [InlineData("America/Mexico_City")]
    [InlineData("Pacific/Kiritimati")]
    [InlineData("Pacific/Pago_Pago")]
    public async Task Summary_GroupsTheSalesByLocalDay(string timeZone)
    {
        var user = await Database.CreateUserAsync(role: UserRole.Administrator);
        var admin = await SignedInClientAsync(user);
        var productId = await Database.CreateProductAsync();
        var shiftId = (Guid)(await Database.ScalarAsync(
            "INSERT INTO cash_shifts (opened_by_user_id, opening_balance, opened_at) VALUES ($1, 0, NOW()) RETURNING id", user.Id))!;
        var before = DaysOf(await SummaryAsync(admin, timeZone));

        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZone);
        var today = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).Date;
        DateTimeOffset StartOf(int daysAgo) => TimeZoneInfo.ConvertTimeToUtc(today.AddDays(-daysAgo), zone);
        await Database.CreateSaleAsync(shiftId, user.Id, StartOf(0), (productId, 2, 10.50m));
        await Database.CreateSaleAsync(shiftId, user.Id, StartOf(0), (productId, 1, 4m));
        await Database.CreateSaleAsync(shiftId, user.Id, StartOf(0).AddSeconds(-1), (productId, 1, 7m));
        await Database.CreateSaleAsync(shiftId, user.Id, StartOf(6), (productId, 1, 3m));
        // Just before the first day
        await Database.CreateSaleAsync(shiftId, user.Id, StartOf(6).AddSeconds(-1), (productId, 1, 100m));

        var summary = await SummaryAsync(admin, timeZone);

        Assert.Equal(
            Enumerable.Range(0, 7).Select(i => today.AddDays(i - 6).ToString("yyyy-MM-dd")),
            summary.GetProperty("days").EnumerateArray().Select(day => day.GetProperty("day").GetString()));
        (long, decimal)[] added = [(1, 3m), (0, 0m), (0, 0m), (0, 0m), (0, 0m), (1, 7m), (2, 25m)];
        Assert.Equal(added, DaysOf(summary).Zip(before, (now, old) => (now.Count - old.Count, now.Amount - old.Amount)));
    }

    [Fact]
    public async Task Summary_CountsProducts_AndListsTheLowestStockFirst()
    {
        var admin = await AdminClientAsync();
        await DeactivateLeftoverProductsAsync();
        var before = (await SummaryAsync(admin)).GetProperty("products");
        var limit = await Database.CreateProductAsync(stockQuantity: 5);
        await Database.CreateProductAsync(stockQuantity: 6);
        await Database.CreateProductAsync(stockQuantity: 0, isActive: false);
        var one = await Database.CreateProductAsync(stockQuantity: 1);

        var summary = await SummaryAsync(admin);

        var products = summary.GetProperty("products");
        Assert.Equal(before.GetProperty("totalCount").GetInt64() + 4, products.GetProperty("totalCount").GetInt64());
        Assert.Equal(3, products.GetProperty("activeCount").GetInt64());
        Assert.Equal(2, products.GetProperty("lowStockCount").GetInt64());
        Assert.Equal(5, summary.GetProperty("lowStockMax").GetInt32());
        Assert.Equal([one, limit], summary.GetProperty("lowStockProducts").EnumerateArray().Select(p => p.GetProperty("id").GetInt32()));
    }

    [Fact]
    public async Task Summary_ListsOnly8LowStockProducts_ButCountsThemAll()
    {
        var admin = await AdminClientAsync();
        await DeactivateLeftoverProductsAsync();
        for (var i = 0; i < 9; i++)
        {
            await Database.CreateProductAsync(stockQuantity: i % 3);
        }

        var summary = await SummaryAsync(admin);

        Assert.Equal([0, 0, 0, 1, 1, 1, 2, 2],
            summary.GetProperty("lowStockProducts").EnumerateArray().Select(p => p.GetProperty("stockQuantity").GetInt32()));
        Assert.Equal(9, summary.GetProperty("products").GetProperty("lowStockCount").GetInt64());
    }

    [Theory]
    [InlineData("")]
    [InlineData("Marte/Olympus")]
    // A Windows id: .NET knows it and PostgreSQL does not
    [InlineData("Central Standard Time (Mexico)")]
    public async Task Summary_WithoutAValidTimeZone_Returns400(string timeZone)
    {
        var admin = await AdminClientAsync();

        var response = await admin.GetAsync(Url + Uri.EscapeDataString(timeZone));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Summary_WithoutSession_Returns401_AndAsClerk_Returns403()
    {
        var clerk = await ClerkClientAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await AnonymousClient().GetAsync(Url + "UTC")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await clerk.GetAsync(Url + "UTC")).StatusCode);
    }
}
