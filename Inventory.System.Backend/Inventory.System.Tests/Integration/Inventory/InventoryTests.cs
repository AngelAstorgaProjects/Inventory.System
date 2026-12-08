using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Inventory.System.Domain.Entities;
using Inventory.System.Tests.Integration.Infrastructure;

namespace Inventory.System.Tests.Integration.Inventory;

public sealed class InventoryTests : IntegrationTest
{
    private static async Task<string?> CodeOf(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    private async Task<int> StockOf(int productId) =>
        (int)(await Database.ScalarAsync("SELECT stock_quantity FROM products WHERE id = $1", productId))!;

    private async Task<long> MovementCountOf(int productId) =>
        (long)(await Database.ScalarAsync("SELECT COUNT(*) FROM stock_movements WHERE product_id = $1", productId))!;

    private static object EntryOf(params (int ProductId, int Quantity)[] lines) =>
        new { lines = lines.Select(line => new { productId = line.ProductId, quantity = line.Quantity }), reason = "Compra" };

    private static object AdjustmentOf(string reason, params (int ProductId, int ActualStock)[] lines) =>
        new { lines = lines.Select(line => new { productId = line.ProductId, actualStock = line.ActualStock }), reason };

    // --- Entry ---

    [Fact]
    public async Task Entry_OfOneProduct_AddsTheQuantity_AndRecordsTheMovement()
    {
        var productId = await Database.CreateProductAsync(name: "Agua", stockQuantity: 4);
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/inventory/entries", EntryOf((productId, 6)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("ids").EnumerateArray().Single().GetString();
        Assert.Equal(10, await StockOf(productId));

        var detail = await admin.GetFromJsonAsync<JsonElement>($"/api/inventory/movements/{id}");
        Assert.Equal("Agua", detail.GetProperty("productName").GetString());
        Assert.Equal("Entry", detail.GetProperty("type").GetString());
        Assert.Equal((4, 10, 6), (detail.GetProperty("previousStock").GetInt32(), detail.GetProperty("newStock").GetInt32(), detail.GetProperty("quantity").GetInt32()));
        Assert.Equal("Compra", detail.GetProperty("reason").GetString());
        Assert.Equal("Test User", detail.GetProperty("userFullName").GetString());
        Assert.True(detail.GetProperty("createdAt").GetDateTimeOffset() > DateTimeOffset.UtcNow.AddMinutes(-5));
    }

    [Fact]
    public async Task Entry_OfSeveralProducts_AddsEachQuantity()
    {
        var first = await Database.CreateProductAsync(stockQuantity: 1);
        var second = await Database.CreateProductAsync();
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/inventory/entries", EntryOf((second, 3), (first, 2)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(2, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("ids").GetArrayLength());
        Assert.Equal((3, 3), (await StockOf(first), await StockOf(second)));
    }

    [Fact]
    public async Task Entry_WithAnInactiveProduct_Returns409_AndSavesNoLine()
    {
        var active = await Database.CreateProductAsync(stockQuantity: 5);
        var inactive = await Database.CreateProductAsync(isActive: false);
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/inventory/entries", EntryOf((active, 2), (inactive, 2)));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("inventory.product_inactive", await CodeOf(response));
        Assert.Equal(5, await StockOf(active));
        Assert.Equal(0, await MovementCountOf(active));
    }

    [Fact]
    public async Task Entry_WithAMissingProduct_Returns404_AndSavesNoLine()
    {
        var active = await Database.CreateProductAsync(stockQuantity: 5);
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/inventory/entries", EntryOf((active, 2), (0, 2)));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("product.not_found", await CodeOf(response));
        Assert.Equal(5, await StockOf(active));
    }

    [Fact]
    public async Task Entry_WithALineOutOfRange_Returns400_AndSavesNoLine()
    {
        var active = await Database.CreateProductAsync(stockQuantity: 5);
        var other = await Database.CreateProductAsync();
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/inventory/entries", EntryOf((active, 2), (other, StockMovement.QuantityMax + 1)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(5, await StockOf(active));
    }

    public static TheoryData<string> InvalidEntries => new()
    {
        """{"lines":[]}""",
        """{"reason":"Compra"}""",
        """{"lines":[{"productId":1,"quantity":0}]}""",
        """{"lines":[{"productId":1,"quantity":-3}]}""",
        """{"lines":[{"productId":1}]}""",
        """{"lines":[{"quantity":1}]}""",
        """{"lines":[null]}""",
        """{"lines":[{"productId":1,"quantity":1},{"productId":1,"quantity":2}]}""",
        $$"""{"lines":[{"productId":1,"quantity":1}],"reason":"{{new string('a', StockMovement.ReasonMaxLength + 1)}}"}""",
        $$"""{"lines":[{{string.Join(",", Enumerable.Range(1, StockMovement.MaxLines + 1).Select(id => $$"""{"productId":{{id}},"quantity":1}"""))}}]}"""
    };

    [Theory]
    [MemberData(nameof(InvalidEntries))]
    public async Task Entry_WithInvalidData_Returns400(string body)
    {
        var admin = await AdminClientAsync();

        var response = await admin.PostAsync("/api/inventory/entries", new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Entries_AtTheSameTime_OnTheSameProduct_ChainTheirMovements()
    {
        const int entries = 8;
        var productId = await Database.CreateProductAsync();
        var admin = await AdminClientAsync();

        var responses = await Task.WhenAll(Enumerable.Range(1, entries)
            .Select(quantity => admin.PostAsJsonAsync("/api/inventory/entries", EntryOf((productId, quantity)))));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
        Assert.Equal(Enumerable.Range(1, entries).Sum(), await StockOf(productId));
        await AssertMovementsChainAsync(productId, entries);
    }

    [Fact]
    public async Task EntryAndAdjustment_AtTheSameTime_ChainTheirMovements()
    {
        var productId = await Database.CreateProductAsync(stockQuantity: 10);
        var admin = await AdminClientAsync();

        var responses = await Task.WhenAll(
            admin.PostAsJsonAsync("/api/inventory/entries", EntryOf((productId, 5))),
            admin.PostAsJsonAsync("/api/inventory/adjustments", AdjustmentOf("Conteo", (productId, 3))));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
        // Whichever ran first, the other one started from its result
        Assert.Contains(await StockOf(productId), new[] { 3, 8 });
        await AssertMovementsChainAsync(productId, 2);
    }

    // Ordered by date, each movement starts where the one before it ended, and the last one is the current stock
    private async Task AssertMovementsChainAsync(int productId, int expectedCount)
    {
        var chain = (string)(await Database.ScalarAsync(
            "SELECT string_agg(previous_stock || '>' || new_stock, ',' ORDER BY created_at, id) FROM stock_movements WHERE product_id = $1",
            productId))!;
        var movements = chain.Split(',').Select(m => m.Split('>').Select(int.Parse).ToArray()).ToList();

        Assert.Equal(expectedCount, movements.Count);
        for (var i = 1; i < movements.Count; i++)
        {
            Assert.Equal(movements[i - 1][1], movements[i][0]);
        }
        Assert.Equal(await StockOf(productId), movements[^1][1]);
    }

    // --- Adjustment ---

    [Fact]
    public async Task Adjust_SetsTheActualStock_AndRecordsTheMovement()
    {
        var productId = await Database.CreateProductAsync(stockQuantity: 10);
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/inventory/adjustments", AdjustmentOf(" Merma ", (productId, 7)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(7, await StockOf(productId));
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("ids").EnumerateArray().Single().GetString();
        var detail = await admin.GetFromJsonAsync<JsonElement>($"/api/inventory/movements/{id}");
        Assert.Equal("Adjustment", detail.GetProperty("type").GetString());
        Assert.Equal((10, 7, -3), (detail.GetProperty("previousStock").GetInt32(), detail.GetProperty("newStock").GetInt32(), detail.GetProperty("quantity").GetInt32()));
        Assert.Equal("Merma", detail.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task EntryAndAdjustment_FixNegativeStock()
    {
        var entered = await Database.CreateProductAsync(stockQuantity: -2);
        var stillNegative = await Database.CreateProductAsync(stockQuantity: -5);
        var adjusted = await Database.CreateProductAsync(stockQuantity: -2);
        var admin = await AdminClientAsync();

        var entry = await admin.PostAsJsonAsync("/api/inventory/entries", EntryOf((entered, 10), (stillNegative, 3)));
        var adjustment = await admin.PostAsJsonAsync("/api/inventory/adjustments", AdjustmentOf("Conteo", (adjusted, 5)));

        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.Created), (entry.StatusCode, adjustment.StatusCode));
        Assert.Equal((8, -2, 5), (await StockOf(entered), await StockOf(stillNegative), await StockOf(adjusted)));
    }

    [Fact]
    public async Task Adjust_SeveralProducts_SetsEachActualStock()
    {
        var first = await Database.CreateProductAsync(stockQuantity: 10);
        var second = await Database.CreateProductAsync();
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/inventory/adjustments", AdjustmentOf("Conteo", (second, 3), (first, 7)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(2, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("ids").GetArrayLength());
        Assert.Equal((7, 3), (await StockOf(first), await StockOf(second)));
    }

    [Fact]
    public async Task Adjust_WithOneLineWithoutChange_Returns409_AndSavesNoLine()
    {
        var changed = await Database.CreateProductAsync(stockQuantity: 10);
        var unchanged = await Database.CreateProductAsync(stockQuantity: 4);
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/inventory/adjustments", AdjustmentOf("Conteo", (changed, 7), (unchanged, 4)));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(10, await StockOf(changed));
        Assert.Equal(0, await MovementCountOf(changed));
    }

    [Fact]
    public async Task Adjust_KeepsThePreviousMovements()
    {
        var productId = await Database.CreateProductAsync();
        var admin = await AdminClientAsync();
        await admin.PostAsJsonAsync("/api/inventory/entries", EntryOf((productId, 5)));
        var before = await Database.ScalarAsync("SELECT new_stock FROM stock_movements WHERE product_id = $1", productId);

        await admin.PostAsJsonAsync("/api/inventory/adjustments", AdjustmentOf("Caducado", (productId, 0)));

        Assert.Equal(2, await MovementCountOf(productId));
        Assert.Equal(before, await Database.ScalarAsync(
            "SELECT new_stock FROM stock_movements WHERE product_id = $1 AND movement_type = 0", productId));
    }

    [Fact]
    public async Task Adjust_ToTheRecordedStock_Returns409()
    {
        var productId = await Database.CreateProductAsync(stockQuantity: 4);
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/inventory/adjustments", AdjustmentOf("Conteo", (productId, 4)));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("inventory.adjustment_without_change", await CodeOf(response));
        Assert.Equal(0, await MovementCountOf(productId));
    }

    [Fact]
    public async Task Adjust_AnInactiveProduct_Returns409()
    {
        var productId = await Database.CreateProductAsync(stockQuantity: 4, isActive: false);
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/inventory/adjustments", AdjustmentOf("Conteo", (productId, 1)));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("inventory.product_inactive", await CodeOf(response));
        Assert.Equal(4, await StockOf(productId));
    }

    [Fact]
    public async Task Adjust_AMissingProduct_Returns404()
    {
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/inventory/adjustments", AdjustmentOf("Conteo", (0, 1)));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public static TheoryData<string> InvalidAdjustments => new()
    {
        """{"lines":[],"reason":"Merma"}""",
        """{"reason":"Merma"}""",
        """{"lines":[{"productId":1,"actualStock":-1}],"reason":"Merma"}""",
        """{"lines":[{"productId":1}],"reason":"Merma"}""",
        """{"lines":[{"actualStock":1}],"reason":"Merma"}""",
        """{"lines":[null],"reason":"Merma"}""",
        """{"lines":[{"productId":1,"actualStock":1},{"productId":1,"actualStock":2}],"reason":"Merma"}""",
        """{"lines":[{"productId":1,"actualStock":1}]}""",
        """{"lines":[{"productId":1,"actualStock":1}],"reason":""}""",
        """{"lines":[{"productId":1,"actualStock":1}],"reason":"   "}""",
        $$"""{"lines":[{"productId":1,"actualStock":1}],"reason":"{{new string('a', StockMovement.ReasonMaxLength + 1)}}"}""",
        $$"""{"lines":[{{string.Join(",", Enumerable.Range(1, StockMovement.MaxLines + 1).Select(id => $$"""{"productId":{{id}},"actualStock":1}"""))}}],"reason":"Merma"}"""
    };

    [Theory]
    [MemberData(nameof(InvalidAdjustments))]
    public async Task Adjust_WithInvalidData_Returns400(string body)
    {
        var admin = await AdminClientAsync();

        var response = await admin.PostAsync("/api/inventory/adjustments", new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // --- Transaction ---

    [Fact]
    public async Task Entry_WhenAMovementFailsAfterTheStockUpdate_RollsBackEveryLine()
    {
        var first = await Database.CreateProductAsync(stockQuantity: 4);
        var second = await Database.CreateProductAsync(stockQuantity: 1);
        var user = await Database.CreateUserAsync(role: Domain.Enums.UserRole.Administrator);
        var admin = await SignedInClientAsync(user);
        // The token stays valid, but saving a movement of this user now breaks the user_id foreign key
        await Database.ExecuteAsync("DELETE FROM user_sessions WHERE user_id = $1", user.Id);
        await Database.ExecuteAsync("DELETE FROM users WHERE id = $1", user.Id);

        var response = await admin.PostAsJsonAsync("/api/inventory/entries", EntryOf((first, 2), (second, 3)));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal((4, 1), (await StockOf(first), await StockOf(second)));
        Assert.Equal(0, await MovementCountOf(first));
    }

    [Fact]
    public async Task UpdateProductStock_WithAStalePreviousStock_ChangesNothing()
    {
        var productId = await Database.CreateProductAsync(stockQuantity: 4);

        var updated = await Database.ScalarAsync("SELECT update_product_stock($1, 3, 9)", productId);

        Assert.False((bool)updated!);
        Assert.Equal(4, await StockOf(productId));
    }

    // --- History ---

    [Fact]
    public async Task List_FiltersBySearchTypeAndDates_NewestFirst()
    {
        var name = "historial-" + Guid.NewGuid().ToString("N")[..8];
        var productId = await Database.CreateProductAsync(name: name);
        var otherId = await Database.CreateProductAsync(name: "otro-" + Guid.NewGuid().ToString("N")[..8]);
        var admin = await AdminClientAsync();
        await admin.PostAsJsonAsync("/api/inventory/entries", EntryOf((productId, 5), (otherId, 1)));
        await admin.PostAsJsonAsync("/api/inventory/adjustments", AdjustmentOf("Merma", (productId, 2)));
        await admin.PostAsJsonAsync("/api/inventory/entries", EntryOf((productId, 1)));
        var from = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddHours(-1).ToString("O"));
        var to = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddHours(1).ToString("O"));

        var all = await admin.GetFromJsonAsync<JsonElement>($"/api/inventory/movements?search={name}&from={from}&to={to}");
        var entries = await admin.GetFromJsonAsync<JsonElement>($"/api/inventory/movements?search={name}&type=Entry");
        var past = await admin.GetFromJsonAsync<JsonElement>($"/api/inventory/movements?search={name}&to={from}");

        var newStocks = all.GetProperty("items").EnumerateArray().Select(m => m.GetProperty("newStock").GetInt32()).ToList();
        Assert.Equal([3, 2, 5], newStocks);
        Assert.Equal(3, all.GetProperty("total").GetInt32());
        Assert.Equal(2, entries.GetProperty("total").GetInt32());
        Assert.All(entries.GetProperty("items").EnumerateArray(), m => Assert.Equal("Entry", m.GetProperty("type").GetString()));
        Assert.Equal(0, past.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task List_FiltersByProductId_WhenAnotherNameContainsTheSameText()
    {
        var name = "exacto-" + Guid.NewGuid().ToString("N")[..8];
        var productId = await Database.CreateProductAsync(name: name);
        var otherId = await Database.CreateProductAsync(name: name + " grande");
        var admin = await AdminClientAsync();
        await admin.PostAsJsonAsync("/api/inventory/entries", EntryOf((productId, 5), (otherId, 1)));

        var page = await admin.GetFromJsonAsync<JsonElement>($"/api/inventory/movements?productId={productId}");

        Assert.Equal(productId, page.GetProperty("items").EnumerateArray().Single().GetProperty("productId").GetInt32());
        Assert.Equal(1, page.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task List_ShowsMovementsOfInactiveProducts()
    {
        var name = "inactivo-" + Guid.NewGuid().ToString("N")[..8];
        var productId = await Database.CreateProductAsync(name: name);
        var admin = await AdminClientAsync();
        await admin.PostAsJsonAsync("/api/inventory/entries", EntryOf((productId, 5)));
        await admin.PatchAsJsonAsync($"/api/products/{productId}/status", new { isActive = false });

        var page = await admin.GetFromJsonAsync<JsonElement>($"/api/inventory/movements?search={name}");

        Assert.Equal(1, page.GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("type=Venta")]
    [InlineData("orderBy=fecha")]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    [InlineData("from=2026-12-02T00:00:00Z&to=2026-12-01T00:00:00Z")]
    public async Task List_WithInvalidQuery_Returns400(string query)
    {
        var admin = await AdminClientAsync();

        var response = await admin.GetAsync($"/api/inventory/movements?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WhenMissing_Returns404()
    {
        var admin = await AdminClientAsync();

        var response = await admin.GetAsync($"/api/inventory/movements/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("inventory.movement_not_found", await CodeOf(response));
    }

    // --- Export ---

    [Theory]
    [InlineData("")]
    [InlineData("from=2026-03-01T00:00:00Z&timeZone=UTC")]
    [InlineData("from=2026-03-01T00:00:00Z&to=2026-03-02T00:00:00Z")]
    [InlineData("from=2026-03-01T00:00:00Z&to=2026-03-02T00:00:00Z&timeZone=Luna/Crater")]
    [InlineData("from=2026-03-02T00:00:00Z&to=2026-03-02T00:00:00Z&timeZone=UTC")]
    [InlineData("from=2026-03-01T00:00:00Z&to=2026-03-02T00:00:00Z&timeZone=UTC&type=Venta")]
    public async Task Export_WithInvalidQuery_Returns400(string query)
    {
        var admin = await AdminClientAsync();

        var response = await admin.GetAsync($"/api/inventory/movements/export?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // --- Permissions ---

    [Fact]
    public async Task EveryEndpoint_AsClerk_Returns403_AndChangesNothing()
    {
        var productId = await Database.CreateProductAsync(stockQuantity: 4);
        var clerk = await ClerkClientAsync();

        var responses = new[]
        {
            await clerk.GetAsync("/api/inventory/movements"),
            await clerk.GetAsync("/api/inventory/movements/export?from=2026-03-01T00:00:00Z&to=2026-03-02T00:00:00Z&timeZone=UTC"),
            await clerk.GetAsync($"/api/inventory/movements/{Guid.NewGuid()}"),
            await clerk.PostAsJsonAsync("/api/inventory/entries", EntryOf((productId, 1))),
            await clerk.PostAsJsonAsync("/api/inventory/adjustments", AdjustmentOf("Conteo", (productId, 1)))
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode));
        Assert.Equal(4, await StockOf(productId));
    }

    [Fact]
    public async Task Movements_WithoutSession_Return401()
    {
        var response = await AnonymousClient().GetAsync("/api/inventory/movements");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
