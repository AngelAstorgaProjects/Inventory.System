using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Inventory.System.Domain.Enums;
using Inventory.System.Tests.Integration.Cash;
using Inventory.System.Tests.Integration.Infrastructure;

namespace Inventory.System.Tests.Integration.Sales;

// Sales charged without a connection and sent later. In the collection of CashTests for the single open shift.
[Collection(CashTests.Collection)]
public sealed class OfflineSalesTests : IntegrationTest
{
    private const string Url = "/api/sales/offline";

    private static async Task<JsonElement> BodyOf(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<string?> CodeOf(HttpResponseMessage response) =>
        (await BodyOf(response)).GetProperty("code").GetString();

    private async Task<(TestUser User, HttpClient Client)> SignInAsync(UserRole role)
    {
        var user = await Database.CreateUserAsync(role: role);
        return (user, await SignedInClientAsync(user));
    }

    // Opened two hours ago, so a sale can be older than now and still inside the shift
    private async Task<Guid> OpenShiftAsync(HttpClient client, decimal openingBalance = 100m)
    {
        var response = await client.PostAsJsonAsync("/api/cash/shifts", new { openingBalance });
        var id = (await BodyOf(response)).GetProperty("id").GetGuid();
        await Database.ExecuteAsync("UPDATE cash_shifts SET opened_at = opened_at - INTERVAL '2 hours' WHERE id = $1", id);
        return id;
    }

    private static async Task CloseShiftAsync(HttpClient client, Guid shiftId, decimal countedCash)
    {
        var response = await client.PostAsJsonAsync($"/api/cash/shifts/{shiftId}/closing", new { countedCash });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static DateTimeOffset AnHourAgo => DateTimeOffset.UtcNow.AddHours(-1);

    private static Task<HttpResponseMessage> SyncAsync(HttpClient client, Guid shiftId, int sellerUserId, decimal amountReceived,
        (int ProductId, int Quantity, decimal UnitPrice)[] items, Guid? id = null, DateTimeOffset? soldAt = null) =>
        client.PostAsJsonAsync(Url, new
        {
            id = id ?? Guid.NewGuid(),
            cashShiftId = shiftId,
            sellerUserId,
            soldAt = soldAt ?? AnHourAgo,
            amountReceived,
            items = items.Select(item => new { productId = item.ProductId, quantity = item.Quantity, unitPrice = item.UnitPrice })
        });

    private static async Task<Guid> SyncOkAsync(HttpClient client, Guid shiftId, int sellerUserId, decimal amountReceived,
        (int ProductId, int Quantity, decimal UnitPrice)[] items, Guid? id = null, DateTimeOffset? soldAt = null)
    {
        var response = await SyncAsync(client, shiftId, sellerUserId, amountReceived, items, id, soldAt);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await BodyOf(response)).GetProperty("id").GetGuid();
    }

    private async Task<int> StockOf(int productId) =>
        (int)(await Database.ScalarAsync("SELECT stock_quantity FROM products WHERE id = $1", productId))!;

    private async Task<long> SaleCountOf(int userId) =>
        (long)(await Database.ScalarAsync("SELECT COUNT(*) FROM sales WHERE user_id = $1", userId))!;

    private static async Task<JsonElement> DetailOf(HttpClient admin, Guid saleId) =>
        await admin.GetFromJsonAsync<JsonElement>($"/api/sales/{saleId}");

    private static (bool Late, bool Price, bool Inactive, bool Time) MarksOf(JsonElement sale) =>
        (sale.GetProperty("isLate").GetBoolean(), sale.GetProperty("hasPriceChange").GetBoolean(),
            sale.GetProperty("hasInactiveProduct").GetBoolean(), sale.GetProperty("soldAtAdjusted").GetBoolean());

    [Fact]
    public async Task Offline_SavesTheSaleAtItsTime_AndTheMovementAtTheSyncTime()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5);
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        var shiftId = await OpenShiftAsync(clerk);
        var soldAt = AnHourAgo;

        var response = await SyncAsync(clerk, shiftId, clerkUser.Id, 50m, [(productId, 2, 10m)], soldAt: soldAt);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var registered = await BodyOf(response);
        Assert.StartsWith("V-", registered.GetProperty("saleNumber").GetString());
        Assert.Equal((20m, 50m, 30m), (registered.GetProperty("total").GetDecimal(), registered.GetProperty("amountReceived").GetDecimal(),
            registered.GetProperty("change").GetDecimal()));
        var saleId = registered.GetProperty("id").GetGuid();
        var sale = await DetailOf(admin, saleId);
        Assert.Equal(soldAt, sale.GetProperty("createdAt").GetDateTimeOffset(), TimeSpan.FromMilliseconds(1));
        Assert.True(sale.GetProperty("syncedAt").GetDateTimeOffset() > DateTimeOffset.UtcNow.AddMinutes(-5));
        Assert.Equal((false, false, false, false), MarksOf(sale));
        Assert.Equal(3, await StockOf(productId));
        var movementAt = (DateTime)(await Database.ScalarAsync("SELECT created_at FROM stock_movements WHERE sale_id = $1", saleId))!;
        Assert.True(movementAt > DateTime.UtcNow.AddMinutes(-5));

        // The history carries the same marks; a sale registered online has none
        var listed = (await admin.GetFromJsonAsync<JsonElement>($"/api/sales?userId={clerkUser.Id}")).GetProperty("items")[0];
        Assert.NotEqual(JsonValueKind.Null, listed.GetProperty("syncedAt").ValueKind);
        Assert.Equal((false, false, false, false), MarksOf(listed));
    }

    [Fact]
    public async Task Offline_MoreThanTheStock_LeavesItNegative()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 1);
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        var shiftId = await OpenShiftAsync(clerk);

        await SyncOkAsync(clerk, shiftId, clerkUser.Id, 30m, [(productId, 3, 10m)]);

        Assert.Equal(-2, await StockOf(productId));
        Assert.Equal("1>-2", await Database.ScalarAsync(
            "SELECT previous_stock || '>' || new_stock FROM stock_movements WHERE product_id = $1", productId));
    }

    [Fact]
    public async Task Offline_KeepsTheChargedPrice_AndMarksTheChange()
    {
        var changed = await Database.CreateProductAsync(unitPrice: 12m, stockQuantity: 5);
        var same = await Database.CreateProductAsync(unitPrice: 3m, stockQuantity: 5);
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        var shiftId = await OpenShiftAsync(clerk);

        var saleId = await SyncOkAsync(clerk, shiftId, clerkUser.Id, 13m, [(changed, 1, 10m), (same, 1, 3m)]);

        var sale = await DetailOf(admin, saleId);
        Assert.Equal(13m, sale.GetProperty("total").GetDecimal());
        Assert.Equal((false, true, false, false), MarksOf(sale));
        var item = sale.GetProperty("items").EnumerateArray().Single(line => line.GetProperty("productId").GetInt32() == changed);
        Assert.Equal((10m, 12m), (item.GetProperty("price").GetDecimal(), item.GetProperty("catalogPrice").GetDecimal()));
    }

    [Fact]
    public async Task Offline_AnInactiveProduct_IsSavedAndMarked()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5, isActive: false);
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        var shiftId = await OpenShiftAsync(clerk);

        var saleId = await SyncOkAsync(clerk, shiftId, clerkUser.Id, 10m, [(productId, 1, 10m)]);

        Assert.Equal((false, false, true, false), MarksOf(await DetailOf(admin, saleId)));
        Assert.Equal(4, await StockOf(productId));
    }

    [Fact]
    public async Task Offline_WithAWrongClock_IsSavedAtTheLimitOfTheShift_AndMarked()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5);
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        var shiftId = await OpenShiftAsync(clerk);

        var saleId = await SyncOkAsync(clerk, shiftId, clerkUser.Id, 10m, [(productId, 1, 10m)], soldAt: DateTimeOffset.UtcNow.AddYears(-3));

        var sale = await DetailOf(admin, saleId);
        Assert.Equal((false, false, false, true), MarksOf(sale));
        var shift = await admin.GetFromJsonAsync<JsonElement>($"/api/cash/shifts/{shiftId}");
        Assert.Equal(shift.GetProperty("openedAt").GetDateTimeOffset(), sale.GetProperty("createdAt").GetDateTimeOffset());
    }

    [Fact]
    public async Task Offline_InAClosedShift_IsLate_AndCountsInItsExpectedCash()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5);
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        var shiftId = await OpenShiftAsync(clerk, 100m);
        // The cash of the pending sale was already in the drawer when it was counted
        await CloseShiftAsync(admin, shiftId, 110m);
        var before = await admin.GetFromJsonAsync<JsonElement>($"/api/cash/shifts/{shiftId}");
        // Another shift is open: the sale must not enter it
        var nextShiftId = await OpenShiftAsync(admin, 50m);

        var saleId = await SyncOkAsync(clerk, shiftId, clerkUser.Id, 10m, [(productId, 1, 10m)]);

        Assert.Equal((10m, 0), (before.GetProperty("difference").GetDecimal(), before.GetProperty("lateSalesCount").GetInt32()));
        var after = await admin.GetFromJsonAsync<JsonElement>($"/api/cash/shifts/{shiftId}");
        Assert.Equal((0m, 1, 10m), (after.GetProperty("difference").GetDecimal(), after.GetProperty("lateSalesCount").GetInt32(),
            after.GetProperty("lateSalesTotal").GetDecimal()));
        Assert.Equal((true, false, false, false), MarksOf(await DetailOf(admin, saleId)));
        var next = await admin.GetFromJsonAsync<JsonElement>("/api/cash/shifts/open");
        Assert.Equal((nextShiftId, 0, 0), (next.GetProperty("id").GetGuid(), next.GetProperty("salesCount").GetInt32(),
            next.GetProperty("lateSalesCount").GetInt32()));
        // The history of shifts carries the same totals
        var shifts = (await admin.GetFromJsonAsync<JsonElement>("/api/cash/shifts?pageSize=100")).GetProperty("items").EnumerateArray();
        Assert.Equal(1, shifts.Single(shift => shift.GetProperty("id").GetGuid() == shiftId).GetProperty("lateSalesCount").GetInt32());
    }

    [Fact]
    public async Task Offline_TheSameIdAtTheSameTimeAndLater_ChargesOnce()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5);
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        var shiftId = await OpenShiftAsync(clerk);
        var id = Guid.NewGuid();
        var soldAt = AnHourAgo;

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => SyncAsync(clerk, shiftId, clerkUser.Id, 10m, [(productId, 1, 10m)], id, soldAt)));
        await CloseShiftAsync(clerk, shiftId, 110m);
        // The price in the catalog does not matter: it is the same sale
        await Database.ExecuteAsync("UPDATE products SET unit_price = 99 WHERE id = $1", productId);
        var later = await SyncAsync(clerk, shiftId, clerkUser.Id, 10m, [(productId, 1, 10m)], id, soldAt);
        var other = await SyncAsync(clerk, shiftId, clerkUser.Id, 20m, [(productId, 2, 10m)], id, soldAt);

        Assert.All(responses.Append(later), response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
        Assert.Equal("sale.id_already_used", await CodeOf(other));
        Assert.Equal(1, await SaleCountOf(clerkUser.Id));
        Assert.Equal(4, await StockOf(productId));
    }

    [Fact]
    public async Task Offline_AfterTheOnlineSaleWithTheSameId_ReturnsIt()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5);
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        var shiftId = await OpenShiftAsync(clerk);
        var id = Guid.NewGuid();
        // Registered, but the answer never reached the device, which then queued the sale
        var online = await BodyOf(await clerk.PostAsJsonAsync("/api/sales",
            new { id, items = new[] { new { productId, quantity = 1 } }, expectedTotal = 10m, amountReceived = 10m }));

        var synced = await SyncAsync(clerk, shiftId, clerkUser.Id, 10m, [(productId, 1, 10m)], id);

        Assert.Equal(HttpStatusCode.Created, synced.StatusCode);
        Assert.Equal(online.GetProperty("saleNumber").GetString(), (await BodyOf(synced)).GetProperty("saleNumber").GetString());
        Assert.Equal(4, await StockOf(productId));
        Assert.Equal(JsonValueKind.Null, (await DetailOf(admin, id)).GetProperty("syncedAt").ValueKind);
    }

    [Fact]
    public async Task Offline_OfAnotherSeller_OnlyAnAdministratorCanSendIt()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5);
        var (sellerUser, seller) = await SignInAsync(UserRole.Clerk);
        var (_, otherClerk) = await SignInAsync(UserRole.Clerk);
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        var shiftId = await OpenShiftAsync(seller);
        // A deactivated seller cannot sign in to send it
        await Database.ExecuteAsync("UPDATE users SET is_active = FALSE WHERE id = $1", sellerUser.Id);

        var refused = await SyncAsync(otherClerk, shiftId, sellerUser.Id, 10m, [(productId, 1, 10m)]);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal("sale.not_seller", await CodeOf(refused));
        Assert.Equal(5, await StockOf(productId));

        var saleId = await SyncOkAsync(admin, shiftId, sellerUser.Id, 10m, [(productId, 1, 10m)]);

        Assert.Equal(sellerUser.Id, (await DetailOf(admin, saleId)).GetProperty("userId").GetInt32());
        Assert.Equal(sellerUser.Id, await Database.ScalarAsync("SELECT user_id FROM stock_movements WHERE sale_id = $1", saleId));
    }

    [Fact]
    public async Task Offline_WithAMissingShiftOrProduct_Returns404_AndSavesNothing()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5);
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        var shiftId = await OpenShiftAsync(clerk);

        var noShift = await SyncAsync(clerk, Guid.NewGuid(), clerkUser.Id, 10m, [(productId, 1, 10m)]);
        var noProduct = await SyncAsync(clerk, shiftId, clerkUser.Id, 20m, [(productId, 1, 10m), (int.MaxValue, 1, 10m)]);

        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (noShift.StatusCode, noProduct.StatusCode));
        Assert.Equal(("cash.shift_not_found", "product.not_found"), (await CodeOf(noShift), await CodeOf(noProduct)));
        Assert.Equal((0, 5), (await SaleCountOf(clerkUser.Id), await StockOf(productId)));
    }

    [Fact]
    public async Task Offline_WithAnAmountBelowTheTotal_Returns409_AndSavesNothing()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5);
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        var shiftId = await OpenShiftAsync(clerk);

        var response = await SyncAsync(clerk, shiftId, clerkUser.Id, 9.99m, [(productId, 1, 10m)]);

        Assert.Equal("sale.amount_received_too_low", await CodeOf(response));
        Assert.Equal((0, 5), (await SaleCountOf(clerkUser.Id), await StockOf(productId)));
    }

    // Each case changes one value of a valid sale; null removes it
    [Theory]
    [InlineData("id", "\"00000000-0000-0000-0000-000000000000\"")]
    [InlineData("id", null)]
    [InlineData("cashShiftId", null)]
    [InlineData("sellerUserId", null)]
    [InlineData("soldAt", null)]
    [InlineData("amountReceived", null)]
    [InlineData("amountReceived", "10.001")]
    [InlineData("items", "[]")]
    [InlineData("items", """[{"productId":PID,"quantity":1}]""")]
    [InlineData("items", """[{"productId":PID,"quantity":0,"unitPrice":10}]""")]
    [InlineData("items", """[{"productId":PID,"quantity":1,"unitPrice":-1}]""")]
    [InlineData("items", """[{"productId":PID,"quantity":1,"unitPrice":1.001}]""")]
    [InlineData("items", """[{"productId":PID,"quantity":9999999,"unitPrice":99999999}]""")]
    [InlineData("items", """[{"productId":PID,"quantity":9999999,"unitPrice":79228162514264337593543950335}]""")]
    [InlineData("items", """[{"productId":PID,"quantity":1,"unitPrice":1},{"productId":PID,"quantity":1,"unitPrice":1}]""")]
    public async Task Offline_WithInvalidData_Returns400_AndSavesNothing(string property, string? value)
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5);
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        var shiftId = await OpenShiftAsync(clerk);
        var body = new JsonObject
        {
            ["id"] = Guid.NewGuid(),
            ["cashShiftId"] = shiftId,
            ["sellerUserId"] = clerkUser.Id,
            ["soldAt"] = AnHourAgo,
            ["amountReceived"] = 10m,
            ["items"] = new JsonArray(new JsonObject { ["productId"] = productId, ["quantity"] = 1, ["unitPrice"] = 10m })
        };
        body.Remove(property);
        if (value is not null)
        {
            body[property] = JsonNode.Parse(value.Replace("PID", productId.ToString()));
        }

        var response = await clerk.PostAsJsonAsync(Url, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal((0, 5), (await SaleCountOf(clerkUser.Id), await StockOf(productId)));
    }

    [Fact]
    public async Task Offline_WithoutSession_Returns401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await AnonymousClient().PostAsJsonAsync(Url, new { })).StatusCode);
    }
}
