using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Inventory.System.Domain.Entities;
using Inventory.System.Tests.Integration.Cash;
using Inventory.System.Tests.Integration.Infrastructure;

namespace Inventory.System.Tests.Integration.StockCounts;

// A count needs the register closed in the whole database, so these tests share the collection of CashTests
[Collection(CashTests.Collection)]
public sealed class StockCountsTests : IntegrationTest
{
    private const string Url = "/api/stock-counts";

    private static async Task<string?> CodeOf(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    private static object CountOf(params (int ProductId, int CountedStock)[] lines) =>
        new { lines = lines.Select(line => new { productId = line.ProductId, countedStock = line.CountedStock }) };

    private static object ResolutionOf(params (int ProductId, int? ActualStock)[] lines) =>
        new { lines = lines.Select(line => new { productId = line.ProductId, actualStock = line.ActualStock }), reason = " Merma " };

    private static async Task<Guid> CountAsync(HttpClient client, params (int ProductId, int CountedStock)[] lines)
    {
        var response = await client.PostAsJsonAsync(Url, CountOf(lines));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task<JsonElement> ItemOf(HttpClient client, Guid countId, int productId) =>
        (await client.GetFromJsonAsync<JsonElement>($"{Url}/{countId}")).GetProperty("items").EnumerateArray()
            .Single(item => item.GetProperty("productId").GetInt32() == productId);

    private async Task<int> StockOf(int productId) =>
        (int)(await Database.ScalarAsync("SELECT stock_quantity FROM products WHERE id = $1", productId))!;

    private async Task<long> MovementCountOf(int productId) =>
        (long)(await Database.ScalarAsync("SELECT COUNT(*) FROM stock_movements WHERE product_id = $1", productId))!;

    private async Task<long> CountsOf(int productId) =>
        (long)(await Database.ScalarAsync("SELECT COUNT(*) FROM stock_count_items WHERE product_id = $1", productId))!;

    // --- Register ---

    [Fact]
    public async Task Register_SavesEachDifference_AndChangesNoStock()
    {
        var missing = await Database.CreateProductAsync(name: "Agua", stockQuantity: 10);
        var matching = await Database.CreateProductAsync(name: "Pan", stockQuantity: 0);
        var admin = await AdminClientAsync();

        var id = await CountAsync(admin, (missing, 7), (matching, 0));

        var detail = await admin.GetFromJsonAsync<JsonElement>($"{Url}/{id}");
        Assert.Equal("Test User", detail.GetProperty("userFullName").GetString());
        Assert.Equal(2, detail.GetProperty("items").GetArrayLength());
        var item = await ItemOf(admin, id, missing);
        Assert.Equal((10, 7, -3), (item.GetProperty("expectedStock").GetInt32(), item.GetProperty("countedStock").GetInt32(), item.GetProperty("difference").GetInt32()));
        Assert.Equal(JsonValueKind.Null, item.GetProperty("resolvedAt").ValueKind);
        Assert.Equal((10, 0), (await StockOf(missing), await StockOf(matching)));
        Assert.Equal(0, await MovementCountOf(missing));
    }

    [Fact]
    public async Task Register_AndResolve_AProductWithNegativeStock()
    {
        var productId = await Database.CreateProductAsync(stockQuantity: -2);
        var admin = await AdminClientAsync();

        var id = await CountAsync(admin, (productId, 0));

        var item = await ItemOf(admin, id, productId);
        Assert.Equal((-2, 2), (item.GetProperty("expectedStock").GetInt32(), item.GetProperty("difference").GetInt32()));
        var resolved = await admin.PostAsJsonAsync($"{Url}/{id}/resolutions", ResolutionOf((productId, 0)));
        Assert.True(resolved.IsSuccessStatusCode, await resolved.Content.ReadAsStringAsync());
        Assert.Equal(0, await StockOf(productId));
    }

    [Fact]
    public async Task Register_WithAnOpenShift_Returns409_AndSavesNothing()
    {
        var productId = await Database.CreateProductAsync(stockQuantity: 10);
        var admin = await AdminClientAsync();
        (await admin.PostAsJsonAsync("/api/cash/shifts", new { openingBalance = 100m })).EnsureSuccessStatusCode();

        var response = await admin.PostAsJsonAsync(Url, CountOf((productId, 7)));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("stock_count.cash_shift_open", await CodeOf(response));
        Assert.Equal(0, await CountsOf(productId));
    }

    [Fact]
    public async Task Register_WithAnInactiveOrMissingProduct_SavesNothing()
    {
        var active = await Database.CreateProductAsync(stockQuantity: 10);
        var inactive = await Database.CreateProductAsync(isActive: false);
        var admin = await AdminClientAsync();

        var withInactive = await admin.PostAsJsonAsync(Url, CountOf((active, 7), (inactive, 0)));
        var withMissing = await admin.PostAsJsonAsync(Url, CountOf((active, 7), (0, 0)));

        Assert.Equal(HttpStatusCode.Conflict, withInactive.StatusCode);
        Assert.Equal("stock_count.product_inactive", await CodeOf(withInactive));
        Assert.Equal(HttpStatusCode.NotFound, withMissing.StatusCode);
        Assert.Equal(0, await CountsOf(active));
    }

    [Theory]
    [InlineData("""{"lines":[]}""")]
    [InlineData("{}")]
    [InlineData("""{"lines":[null]}""")]
    [InlineData("""{"lines":[{"productId":1}]}""")]
    [InlineData("""{"lines":[{"productId":1,"countedStock":null}]}""")]
    [InlineData("""{"lines":[{"productId":1,"countedStock":-1}]}""")]
    [InlineData("""{"lines":[{"productId":1,"countedStock":1.5}]}""")]
    [InlineData("""{"lines":[{"productId":1,"countedStock":1},{"productId":1,"countedStock":2}]}""")]
    public async Task Register_WithInvalidData_Returns400(string body)
    {
        var admin = await AdminClientAsync();

        var response = await admin.PostAsync(Url, new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // --- Resolve ---

    [Fact]
    public async Task Resolve_WithAndWithoutAdjustment_ChangesOnlyTheAdjustedStock_AndKeepsTheDifference()
    {
        var adjusted = await Database.CreateProductAsync(stockQuantity: 10);
        var kept = await Database.CreateProductAsync(stockQuantity: 5);
        var admin = await AdminClientAsync();
        var id = await CountAsync(admin, (adjusted, 7), (kept, 6));

        var response = await admin.PostAsJsonAsync($"{Url}/{id}/resolutions", ResolutionOf((adjusted, 7), (kept, null)));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal((7, 5), (await StockOf(adjusted), await StockOf(kept)));
        var withMovement = await ItemOf(admin, id, adjusted);
        var withoutMovement = await ItemOf(admin, id, kept);
        Assert.Equal((10, -3, 7), (withMovement.GetProperty("expectedStock").GetInt32(), withMovement.GetProperty("difference").GetInt32(), withMovement.GetProperty("currentStock").GetInt32()));
        Assert.Equal("Merma", withMovement.GetProperty("resolutionReason").GetString());
        Assert.Equal("Test User", withMovement.GetProperty("resolvedByFullName").GetString());
        var movement = await admin.GetFromJsonAsync<JsonElement>($"/api/inventory/movements/{withMovement.GetProperty("stockMovementId").GetGuid()}");
        Assert.Equal(("Resolution", adjusted), (movement.GetProperty("type").GetString(), movement.GetProperty("productId").GetInt32()));
        var listed = await admin.GetFromJsonAsync<JsonElement>($"/api/inventory/movements?page=1&pageSize=10&productId={adjusted}");
        Assert.Equal(id, Assert.Single(listed.GetProperty("items").EnumerateArray()).GetProperty("stockCountId").GetGuid());
        Assert.NotEqual(JsonValueKind.Null, withoutMovement.GetProperty("resolvedAt").ValueKind);
        Assert.Equal(JsonValueKind.Null, withoutMovement.GetProperty("stockMovementId").ValueKind);
    }

    [Fact]
    public async Task Resolve_WithOneInvalidLine_Returns409_AndResolvesNoLine()
    {
        var different = await Database.CreateProductAsync(stockQuantity: 10);
        var matching = await Database.CreateProductAsync(stockQuantity: 5);
        var admin = await AdminClientAsync();
        var id = await CountAsync(admin, (different, 7), (matching, 5));

        var response = await admin.PostAsJsonAsync($"{Url}/{id}/resolutions", ResolutionOf((different, 7), (matching, 4)));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("stock_count.no_pending_difference", await CodeOf(response));
        Assert.Equal(10, await StockOf(different));
        Assert.Equal(JsonValueKind.Null, (await ItemOf(admin, id, different)).GetProperty("resolvedAt").ValueKind);
    }

    [Fact]
    public async Task Resolve_TheSameDifferenceAtTheSameTime_AdjustsOnce()
    {
        var productId = await Database.CreateProductAsync(stockQuantity: 10);
        var admin = await AdminClientAsync();
        var id = await CountAsync(admin, (productId, 7));

        // Different stocks, so the second one is not rejected just for leaving the stock unchanged
        var responses = await Task.WhenAll(new[] { 6, 7, 8 }
            .Select(stock => admin.PostAsJsonAsync($"{Url}/{id}/resolutions", ResolutionOf((productId, stock)))));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.NoContent);
        Assert.Equal(2, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, await MovementCountOf(productId));
    }

    [Fact]
    public async Task Resolve_AMissingCountOrAProductOutsideIt_Returns404()
    {
        var counted = await Database.CreateProductAsync(stockQuantity: 10);
        var other = await Database.CreateProductAsync(stockQuantity: 10);
        var admin = await AdminClientAsync();
        var id = await CountAsync(admin, (counted, 7));

        var missing = await admin.PostAsJsonAsync($"{Url}/{Guid.NewGuid()}/resolutions", ResolutionOf((counted, 7)));
        var outside = await admin.PostAsJsonAsync($"{Url}/{id}/resolutions", ResolutionOf((other, 7)));

        Assert.Equal("stock_count.not_found", await CodeOf(missing));
        Assert.Equal("stock_count.product_not_counted", await CodeOf(outside));
        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (missing.StatusCode, outside.StatusCode));
    }

    public static TheoryData<string> InvalidResolutions => new()
    {
        """{"lines":[],"reason":"Merma"}""",
        """{"lines":[{"productId":1}],"reason":"Merma"}""",
        """{"lines":[{"productId":1,"actualStock":-1}],"reason":"Merma"}""",
        """{"lines":[{"productId":1,"actualStock":1},{"productId":1,"actualStock":null}],"reason":"Merma"}""",
        """{"lines":[{"productId":1,"actualStock":null}]}""",
        """{"lines":[{"productId":1,"actualStock":null}],"reason":"  "}""",
        $$"""{"lines":[{"productId":1,"actualStock":null}],"reason":"{{new string('a', StockMovement.ReasonMaxLength + 1)}}"}"""
    };

    [Theory]
    [MemberData(nameof(InvalidResolutions))]
    public async Task Resolve_WithInvalidData_Returns400(string body)
    {
        var admin = await AdminClientAsync();

        var response = await admin.PostAsync($"{Url}/{Guid.NewGuid()}/resolutions", new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // --- List and detail ---

    [Fact]
    public async Task List_FiltersByProductPendingAndDates_NewestFirst_WithItsTotals()
    {
        var name = "conteo-" + Guid.NewGuid().ToString("N")[..8];
        var productId = await Database.CreateProductAsync(name: name, stockQuantity: 10);
        var other = await Database.CreateProductAsync(stockQuantity: 5);
        var admin = await AdminClientAsync();
        var pending = await CountAsync(admin, (productId, 7), (other, 4));
        await admin.PostAsJsonAsync($"{Url}/{pending}/resolutions", ResolutionOf((other, null)));
        var matching = await CountAsync(admin, (productId, 10));
        await CountAsync(admin, (other, 5));
        var now = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddHours(-1).ToString("O"));

        var all = await admin.GetFromJsonAsync<JsonElement>($"{Url}?search={name}&from={now}");
        var onlyPending = await admin.GetFromJsonAsync<JsonElement>($"{Url}?search={name}&hasPending=true");
        var past = await admin.GetFromJsonAsync<JsonElement>($"{Url}?search={name}&to={now}");

        Assert.Equal([matching, pending], all.GetProperty("items").EnumerateArray().Select(count => count.GetProperty("id").GetGuid()));
        Assert.Equal(2, all.GetProperty("total").GetInt32());
        var item = onlyPending.GetProperty("items").EnumerateArray().Single();
        Assert.Equal((2, 2, 1), (item.GetProperty("productsCount").GetInt32(), item.GetProperty("differencesCount").GetInt32(), item.GetProperty("pendingCount").GetInt32()));
        Assert.Equal(0, past.GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    [InlineData("hasPending=si")]
    [InlineData("from=2026-12-02T00:00:00Z&to=2026-12-01T00:00:00Z")]
    public async Task List_WithInvalidQuery_Returns400(string query)
    {
        var admin = await AdminClientAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{Url}?{query}")).StatusCode);
    }

    [Fact]
    public async Task GetById_WhenMissing_Returns404()
    {
        var admin = await AdminClientAsync();

        var response = await admin.GetAsync($"{Url}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("stock_count.not_found", await CodeOf(response));
    }

    // --- Permissions ---

    [Fact]
    public async Task EveryEndpoint_AsClerk_Returns403_AndSavesNothing()
    {
        var productId = await Database.CreateProductAsync(stockQuantity: 4);
        var clerk = await ClerkClientAsync();

        var responses = new[]
        {
            await clerk.GetAsync(Url),
            await clerk.GetAsync($"{Url}/{Guid.NewGuid()}"),
            await clerk.PostAsJsonAsync(Url, CountOf((productId, 1))),
            await clerk.PostAsJsonAsync($"{Url}/{Guid.NewGuid()}/resolutions", ResolutionOf((productId, 1)))
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode));
        Assert.Equal(0, await CountsOf(productId));
    }
}
