using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Inventory.System.Domain.Enums;
using Inventory.System.Tests.Integration.Cash;
using Inventory.System.Tests.Integration.Infrastructure;

namespace Inventory.System.Tests.Integration.Sales;

// Selling needs the single open shift of the whole database, so these tests share the collection of CashTests:
// xUnit runs them one after the other, and each test removes its sales, shifts and movements when it ends.
[Collection(CashTests.Collection)]
public sealed class SalesTests : IntegrationTest
{
    private static async Task<JsonElement> BodyOf(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<string?> CodeOf(HttpResponseMessage response) =>
        (await BodyOf(response)).GetProperty("code").GetString();

    private async Task<(TestUser User, HttpClient Client)> SignInAsync(UserRole role)
    {
        var user = await Database.CreateUserAsync(role: role);
        return (user, await SignedInClientAsync(user));
    }

    private static async Task<Guid> OpenShiftAsync(HttpClient client, decimal openingBalance = 100m)
    {
        var response = await client.PostAsJsonAsync("/api/cash/shifts", new { openingBalance });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await BodyOf(response)).GetProperty("id").GetGuid();
    }

    private static Task<HttpResponseMessage> SellAsync(HttpClient client, decimal expectedTotal, decimal amountReceived,
        params (int ProductId, int Quantity)[] items) =>
        SellWithIdAsync(client, Guid.NewGuid(), expectedTotal, amountReceived, items);

    private static Task<HttpResponseMessage> SellWithIdAsync(HttpClient client, Guid id, decimal expectedTotal, decimal amountReceived,
        params (int ProductId, int Quantity)[] items) =>
        client.PostAsJsonAsync("/api/sales", new
        {
            id,
            items = items.Select(item => new { productId = item.ProductId, quantity = item.Quantity }),
            expectedTotal,
            amountReceived
        });

    private static async Task<JsonElement> SellOkAsync(HttpClient client, decimal expectedTotal, decimal amountReceived,
        params (int ProductId, int Quantity)[] items)
    {
        var response = await SellAsync(client, expectedTotal, amountReceived, items);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await BodyOf(response);
    }

    private async Task<int> StockOf(int productId) =>
        (int)(await Database.ScalarAsync("SELECT stock_quantity FROM products WHERE id = $1", productId))!;

    private async Task<long> SaleCountOf(int userId) =>
        (long)(await Database.ScalarAsync("SELECT COUNT(*) FROM sales WHERE user_id = $1", userId))!;

    private async Task<long> MovementCountOf(int productId) =>
        (long)(await Database.ScalarAsync("SELECT COUNT(*) FROM stock_movements WHERE product_id = $1", productId))!;

    // "previous>new" of each movement of the product, oldest first
    private async Task<string?> MovementsOf(int productId) =>
        (string?)await Database.ScalarAsync(
            "SELECT string_agg(previous_stock || '>' || new_stock, ',' ORDER BY created_at) FROM stock_movements WHERE product_id = $1",
            productId);

    // Asserts the failed sale left nothing: no sale, no movement and the same stock
    private async Task AssertNothingSaved(int userId, params (int ProductId, int Stock)[] products)
    {
        Assert.Equal(0, await SaleCountOf(userId));
        foreach (var (productId, stock) in products)
        {
            Assert.Equal(stock, await StockOf(productId));
            Assert.Equal(0, await MovementCountOf(productId));
        }
    }

    // --- Movements report ---

    // Inserted directly, for dates the API cannot set
    private Task CreateMovementAsync(int productId, int userId, int type, int previousStock, int newStock, string createdAt, Guid? saleId = null) =>
        Database.ExecuteAsync(
            "INSERT INTO stock_movements (product_id, user_id, sale_id, movement_type, previous_stock, new_stock, created_at) " +
            "VALUES ($1, $2, NULLIF($3, '')::uuid, $4, $5, $6, $7)",
            productId, userId, saleId?.ToString() ?? "", (short)type, previousStock, newStock, DateTimeOffset.Parse(createdAt));

    private static async Task<IXLWorksheet> SheetOf(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", response.Content.Headers.ContentType?.MediaType);
        return new XLWorkbook(await response.Content.ReadAsStreamAsync()).Worksheet(1);
    }

    [Fact]
    public async Task Export_HasEveryMovementOfThePeriod_WithTheSaleDataAndLocalDates()
    {
        var name = "reporte-" + Guid.NewGuid().ToString("N")[..8];
        var productId = await Database.CreateProductAsync(name: name, unitPrice: 99m);
        var (user, admin) = await SignInAsync(UserRole.Administrator);
        var shiftId = await OpenShiftAsync(admin);
        var saleId = await Database.CreateSaleAsync(shiftId, user.Id, DateTimeOffset.Parse("2026-03-02T06:30:00Z"), (productId, 3, 12.5m));
        await CreateMovementAsync(productId, user.Id, 0, 0, 100, "2026-03-01T06:59:59Z");
        // More than one page of the list
        for (var stock = 100; stock < 112; stock++)
        {
            await CreateMovementAsync(productId, user.Id, 0, stock, stock + 1, "2026-03-01T07:00:00Z");
        }
        await CreateMovementAsync(productId, user.Id, 2, 112, 109, "2026-03-02T06:30:00Z", saleId);
        await CreateMovementAsync(productId, user.Id, 1, 109, 1, "2026-03-03T07:00:00Z");

        // March 1 and 2 in Hermosillo (UTC-7)
        const string period = "from=2026-03-01T07:00:00Z&to=2026-03-03T07:00:00Z&timeZone=America/Hermosillo";

        var all = await SheetOf(await admin.GetAsync($"/api/inventory/movements/export?{period}&search={name}"));
        var sales = await SheetOf(await admin.GetAsync($"/api/inventory/movements/export?{period}&search={name}&type=Sale"));

        Assert.Equal(7 + 13, all.LastRowUsed()!.RowNumber());
        Assert.Equal("01/03/2026 a 02/03/2026", all.Cell("B2").GetString());
        Assert.Equal(("Todos", name, "Test User"), (all.Cell("B3").GetString(), all.Cell("B4").GetString(), all.Cell("B5").GetString()));
        Assert.Equal(("Venta", 8), (sales.Cell("B3").GetString(), sales.LastRowUsed()!.RowNumber()));

        // Newest first. The sale shows its local date and the price applied, not the current one.
        var sale = all.Row(8);
        Assert.Equal(new DateTime(2026, 3, 1, 23, 30, 0), sale.Cell(1).GetDateTime());
        Assert.Equal((name, "Venta", -3), (sale.Cell(2).GetString(), sale.Cell(4).GetString(), sale.Cell(5).GetValue<int>()));
        Assert.Equal((112, 109, "Test User"), (sale.Cell(6).GetValue<int>(), sale.Cell(7).GetValue<int>(), sale.Cell(9).GetString()));
        Assert.Equal(await Database.ScalarAsync("SELECT sale_number FROM sales WHERE id = $1", saleId), sale.Cell(10).GetString());
        Assert.Equal((12.5m, 37.5m), (sale.Cell(11).GetValue<decimal>(), sale.Cell(12).GetValue<decimal>()));
        Assert.Equal("Entrada", all.Cell("D9").GetString());
        Assert.True(all.Cell("J9").IsEmpty() && all.Cell("K9").IsEmpty() && all.Cell("L9").IsEmpty());
    }

    // --- Register ---

    [Fact]
    public async Task Register_OneProduct_AsClerk_SavesTheSaleItemStockAndMovement()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 12.5m, stockQuantity: 10);
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        var shiftId = await OpenShiftAsync(clerk);

        var response = await SellAsync(clerk, 25m, 30m, (productId, 2));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await BodyOf(response);
        var saleId = created.GetProperty("id").GetGuid();
        Assert.Matches(@"^V-\d{8}$", created.GetProperty("saleNumber").GetString());
        Assert.Equal((25m, 30m, 5m), (created.GetProperty("total").GetDecimal(), created.GetProperty("amountReceived").GetDecimal(),
            created.GetProperty("change").GetDecimal()));
        Assert.EndsWith($"/api/sales/{saleId}", response.Headers.Location!.ToString());

        var stored = await Database.ScalarAsync(
            "SELECT row(user_id, cash_shift_id, payment_method, total_amount, amount_received, change_given)::text FROM sales WHERE id = $1", saleId);
        Assert.Equal($"({clerkUser.Id},{shiftId},0,25.00,30.00,5.00)", stored);
        Assert.Equal("(2,12.50)", await Database.ScalarAsync("SELECT row(quantity, price)::text FROM sale_items WHERE sale_id = $1", saleId));
        Assert.Equal(8, await StockOf(productId));
        Assert.Equal("(2,10,8)", await Database.ScalarAsync(
            "SELECT row(movement_type, previous_stock, new_stock)::text FROM stock_movements WHERE sale_id = $1 AND product_id = $2", saleId, productId));
    }

    [Fact]
    public async Task Register_SeveralProducts_InAShiftOpenedByAnotherUser_ChainsTheMovements()
    {
        var water = await Database.CreateProductAsync(unitPrice: 15m, stockQuantity: 10);
        var bread = await Database.CreateProductAsync(unitPrice: 4.5m, stockQuantity: 3);
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        var (_, clerk) = await SignInAsync(UserRole.Clerk);
        await OpenShiftAsync(admin);

        var first = await SellOkAsync(clerk, 43.5m, 50m, (water, 2), (bread, 3));
        var second = await SellOkAsync(clerk, 15m, 15m, (water, 1));

        Assert.Equal((7, 0), (await StockOf(water), await StockOf(bread)));
        Assert.Equal("10>8,8>7", await MovementsOf(water));
        Assert.Equal("3>0", await MovementsOf(bread));
        Assert.NotEqual(first.GetProperty("saleNumber").GetString(), second.GetProperty("saleNumber").GetString());
        Assert.Equal(6.5m, first.GetProperty("change").GetDecimal());
    }

    [Fact]
    public async Task Register_KeepsThePriceOfTheSale_WhenTheProductPriceChangesLater()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 20m, stockQuantity: 5);
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        await OpenShiftAsync(admin);
        var saleId = (await SellOkAsync(admin, 40m, 40m, (productId, 2))).GetProperty("id").GetGuid();

        await Database.ExecuteAsync("UPDATE products SET unit_price = 99 WHERE id = $1", productId);

        var detail = await admin.GetFromJsonAsync<JsonElement>($"/api/sales/{saleId}");
        Assert.Equal(40m, detail.GetProperty("total").GetDecimal());
        Assert.Equal(20m, detail.GetProperty("items")[0].GetProperty("price").GetDecimal());
    }

    [Fact]
    public async Task Register_WhenThePriceChangedSinceTheScreenShowedIt_Returns409_AndSavesNothing()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 11m, stockQuantity: 5);
        var (adminUser, admin) = await SignInAsync(UserRole.Administrator);
        await OpenShiftAsync(admin);

        var response = await SellAsync(admin, 10m, 20m, (productId, 1));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("sale.total_changed", await CodeOf(response));
        await AssertNothingSaved(adminUser.Id, (productId, 5));
    }

    [Fact]
    public async Task Register_WithoutAnOpenShift_Returns409_AndSavesNothing()
    {
        var productId = await Database.CreateProductAsync(stockQuantity: 5);
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);

        var response = await SellAsync(clerk, 10m, 10m, (productId, 1));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("cash.no_open_shift", await CodeOf(response));
        await AssertNothingSaved(clerkUser.Id, (productId, 5));
    }

    [Fact]
    public async Task Register_AfterTheShiftIsClosed_Returns409()
    {
        var productId = await Database.CreateProductAsync(stockQuantity: 5);
        var (adminUser, admin) = await SignInAsync(UserRole.Administrator);
        var shiftId = await OpenShiftAsync(admin);
        await admin.PostAsJsonAsync($"/api/cash/shifts/{shiftId}/closing", new { countedCash = 100m });

        var response = await SellAsync(admin, 10m, 10m, (productId, 1));

        Assert.Equal("cash.no_open_shift", await CodeOf(response));
        await AssertNothingSaved(adminUser.Id, (productId, 5));
    }

    [Theory]
    [InlineData("""{"items":[],"expectedTotal":0,"amountReceived":0}""")]
    [InlineData("""{"id":"0a0f5b4e-5d55-4c1d-9a0e-3f6f3f1f2a10","expectedTotal":10,"amountReceived":10}""")]
    [InlineData("""{"items":[{"productId":PID,"quantity":0}],"expectedTotal":0,"amountReceived":0}""")]
    [InlineData("""{"items":[{"productId":PID,"quantity":10000000}],"expectedTotal":10,"amountReceived":10}""")]
    [InlineData("""{"items":[{"productId":PID}],"expectedTotal":10,"amountReceived":10}""")]
    [InlineData("""{"items":[{"productId":PID,"quantity":1},{"productId":PID,"quantity":1}],"expectedTotal":20,"amountReceived":20}""")]
    [InlineData("""{"items":[{"productId":PID,"quantity":1}],"expectedTotal":10}""")]
    [InlineData("""{"items":[{"productId":PID,"quantity":1}],"expectedTotal":10,"amountReceived":null}""")]
    [InlineData("""{"items":[{"productId":PID,"quantity":1}],"expectedTotal":10,"amountReceived":-1}""")]
    [InlineData("""{"items":[{"productId":PID,"quantity":1}],"expectedTotal":10,"amountReceived":10.001}""")]
    public async Task Register_WithInvalidData_Returns400_AndSavesNothing(string body)
    {
        var productId = await Database.CreateProductAsync(stockQuantity: 5);
        var (adminUser, admin) = await SignInAsync(UserRole.Administrator);
        await OpenShiftAsync(admin);

        var response = await admin.PostAsync("/api/sales",
            new StringContent(body.Replace("PID", productId.ToString()).Replace("{\"items\"", $"{{\"id\":\"{Guid.NewGuid()}\",\"items\""),
                Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertNothingSaved(adminUser.Id, (productId, 5));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\"id\":\"00000000-0000-0000-0000-000000000000\",")]
    public async Task Register_WithoutAnId_Returns400_AndSavesNothing(string id)
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5);
        var (adminUser, admin) = await SignInAsync(UserRole.Administrator);
        await OpenShiftAsync(admin);

        var response = await admin.PostAsync("/api/sales", new StringContent(
            $$"""{{{id}}"items":[{"productId":{{productId}},"quantity":1}],"expectedTotal":10,"amountReceived":10}""",
            Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertNothingSaved(adminUser.Id, (productId, 5));
    }

    // --- The same sale sent again, because its answer was lost ---

    [Fact]
    public async Task Register_TheSameIdTwice_ReturnsTheFirstSale_AndChargesOnce()
    {
        var first = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 1);
        var second = await Database.CreateProductAsync(unitPrice: 5m, stockQuantity: 5);
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        await OpenShiftAsync(clerk);
        var id = Guid.NewGuid();

        var original = await SellWithIdAsync(clerk, id, 15m, 20m, (first, 1), (second, 1));
        // The order of the items does not make it another sale, and the stock it took is not missing
        var again = await SellWithIdAsync(clerk, id, 15m, 20m, (second, 1), (first, 1));

        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.Created), (original.StatusCode, again.StatusCode));
        var sale = await BodyOf(original);
        Assert.Equal(id, sale.GetProperty("id").GetGuid());
        var repeated = await BodyOf(again);
        Assert.Equal((id, sale.GetProperty("saleNumber").GetString(), 15m, 20m, 5m),
            (repeated.GetProperty("id").GetGuid(), repeated.GetProperty("saleNumber").GetString(), repeated.GetProperty("total").GetDecimal(),
                repeated.GetProperty("amountReceived").GetDecimal(), repeated.GetProperty("change").GetDecimal()));
        Assert.Equal(1, await SaleCountOf(clerkUser.Id));
        Assert.Equal((0, 4), (await StockOf(first), await StockOf(second)));
    }

    [Fact]
    public async Task Register_TheSameIdAtTheSameTime_ChargesOnce()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5);
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        await OpenShiftAsync(clerk);
        var id = Guid.NewGuid();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => SellWithIdAsync(clerk, id, 10m, 10m, (productId, 1))));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
        Assert.Equal(1, await SaleCountOf(clerkUser.Id));
        Assert.Equal(4, await StockOf(productId));
    }

    [Fact]
    public async Task Register_TheSameIdAfterTheShiftClosed_ReturnsTheFirstSale()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5);
        var (_, clerk) = await SignInAsync(UserRole.Clerk);
        var shiftId = await OpenShiftAsync(clerk);
        var id = Guid.NewGuid();
        var sale = await BodyOf(await SellWithIdAsync(clerk, id, 10m, 10m, (productId, 1)));
        await clerk.PostAsJsonAsync($"/api/cash/shifts/{shiftId}/closing", new { countedCash = 110m });

        var again = await SellWithIdAsync(clerk, id, 10m, 10m, (productId, 1));

        Assert.Equal(HttpStatusCode.Created, again.StatusCode);
        Assert.Equal(sale.GetProperty("saleNumber").GetString(), (await BodyOf(again)).GetProperty("saleNumber").GetString());
    }

    [Fact]
    public async Task Register_TheSameIdWithOtherData_Returns409_AndSavesNothingElse()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5);
        var other = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5);
        var (_, clerk) = await SignInAsync(UserRole.Clerk);
        var (adminUser, admin) = await SignInAsync(UserRole.Administrator);
        await OpenShiftAsync(clerk);
        var id = Guid.NewGuid();
        await SellWithIdAsync(clerk, id, 10m, 10m, (productId, 1));

        var otherProduct = await SellWithIdAsync(clerk, id, 10m, 10m, (other, 1));
        var otherQuantity = await SellWithIdAsync(clerk, id, 20m, 20m, (productId, 2));
        var otherSeller = await SellWithIdAsync(admin, id, 10m, 10m, (productId, 1));

        foreach (var response in new[] { otherProduct, otherQuantity, otherSeller })
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("sale.id_already_used", await CodeOf(response));
        }

        Assert.Equal((4, 5), (await StockOf(productId), await StockOf(other)));
        Assert.Equal(0, await SaleCountOf(adminUser.Id));
    }

    [Fact]
    public async Task Register_WithMoreThan100Products_Returns400()
    {
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        await OpenShiftAsync(admin);

        var response = await SellAsync(admin, 101m, 101m, Enumerable.Range(1, 101).Select(id => (id, 1)).ToArray());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_AMissingProduct_Returns404_AndSavesNothing()
    {
        var productId = await Database.CreateProductAsync(stockQuantity: 5);
        var (adminUser, admin) = await SignInAsync(UserRole.Administrator);
        await OpenShiftAsync(admin);

        var response = await SellAsync(admin, 20m, 20m, (productId, 1), (int.MaxValue, 1));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("product.not_found", await CodeOf(response));
        await AssertNothingSaved(adminUser.Id, (productId, 5));
    }

    [Fact]
    public async Task Register_Conflicts_Return409_AndSaveNothing()
    {
        var active = await Database.CreateProductAsync(name: "Agua", unitPrice: 10m, stockQuantity: 2);
        var inactive = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5, isActive: false);
        var (adminUser, admin) = await SignInAsync(UserRole.Administrator);
        await OpenShiftAsync(admin);

        var inactiveSale = await SellAsync(admin, 20m, 20m, (active, 1), (inactive, 1));
        var tooMany = await SellAsync(admin, 30m, 30m, (active, 3));
        var tooLittle = await SellAsync(admin, 20m, 19.99m, (active, 2));

        Assert.All([inactiveSale, tooMany, tooLittle], response => Assert.Equal(HttpStatusCode.Conflict, response.StatusCode));
        Assert.Equal("sale.product_inactive", await CodeOf(inactiveSale));
        var insufficient = await BodyOf(tooMany);
        Assert.Equal("sale.insufficient_stock", insufficient.GetProperty("code").GetString());
        Assert.Contains("Agua", insufficient.GetProperty("title").GetString());
        Assert.Equal("sale.amount_received_too_low", await CodeOf(tooLittle));
        await AssertNothingSaved(adminUser.Id, (active, 2), (inactive, 5));
    }

    // The database no longer forbids negative stock: only this check keeps an online sale from selling what is not there
    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public async Task Register_Online_WithoutStock_Returns409_AndSavesNothing(int stock)
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: stock);
        var (adminUser, admin) = await SignInAsync(UserRole.Administrator);
        await OpenShiftAsync(admin);

        var response = await SellAsync(admin, 10m, 10m, (productId, 1));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("quedan 0 uds.", (await BodyOf(response)).GetProperty("title").GetString());
        await AssertNothingSaved(adminUser.Id, (productId, stock));
    }

    [Fact]
    public async Task Register_WhenAStepFailsAfterTheFirstWrites_RollsBackEverything()
    {
        var first = await Database.CreateProductAsync(stockQuantity: 5);
        var second = await Database.CreateProductAsync(stockQuantity: 5);
        var (adminUser, admin) = await SignInAsync(UserRole.Administrator);
        await OpenShiftAsync(admin);
        // The movement of the second product fails after the sale, its items and the first movement are written
        var name = "fail_" + Guid.NewGuid().ToString("N");
        await Database.ExecuteAsync($"CREATE FUNCTION {name}() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'test'; END $$");
        await Database.ExecuteAsync(
            $"CREATE TRIGGER {name} BEFORE INSERT ON stock_movements FOR EACH ROW WHEN (NEW.product_id = {second}) EXECUTE FUNCTION {name}()");

        try
        {
            var response = await SellAsync(admin, 20m, 20m, (first, 1), (second, 1));

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            await AssertNothingSaved(adminUser.Id, (first, 5), (second, 5));
            Assert.Equal(0L, await Database.ScalarAsync(
                "SELECT COUNT(*) FROM sale_items WHERE product_id = ANY($1)", new[] { first, second }));
        }
        finally
        {
            await Database.ExecuteAsync($"DROP TRIGGER {name} ON stock_movements");
            await Database.ExecuteAsync($"DROP FUNCTION {name}()");
        }
    }

    [Fact]
    public async Task Sales_AtTheSameTime_OfTheSameProduct_NeverSellMoreThanTheStock()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 5);
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        var (_, clerk) = await SignInAsync(UserRole.Clerk);
        await OpenShiftAsync(admin);

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => SellAsync(i % 2 == 0 ? admin : clerk, 10m, 10m, (productId, 1))));

        Assert.Equal(5, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
        Assert.All(responses.Where(response => response.StatusCode != HttpStatusCode.Created),
            response => Assert.Equal(HttpStatusCode.Conflict, response.StatusCode));
        Assert.Equal(0, await StockOf(productId));
        Assert.Equal("5>4,4>3,3>2,2>1,1>0", await MovementsOf(productId));
    }

    [Fact]
    public async Task SalesAndClosing_AtTheSameTime_LeaveNoSaleOutsideTheExpectedCash()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 50);
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        var shiftId = await OpenShiftAsync(admin, 100m);

        var sales = Enumerable.Range(0, 6).Select(_ => SellAsync(admin, 10m, 10m, (productId, 1))).ToList();
        var closing = admin.PostAsJsonAsync($"/api/cash/shifts/{shiftId}/closing", new { countedCash = 100m });
        var responses = await Task.WhenAll(sales);

        var closed = await BodyOf(await closing);
        Assert.All(responses, response => Assert.Contains(response.StatusCode, new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }));
        var sold = responses.Count(response => response.StatusCode == HttpStatusCode.Created);
        var inShift = (decimal)(await Database.ScalarAsync("SELECT COALESCE(SUM(total_amount), 0) FROM sales WHERE cash_shift_id = $1", shiftId))!;
        // Every sale saved is in the shift, and the closing counted all of them
        Assert.Equal(sold * 10m, inShift);
        Assert.Equal(100m + inShift, closed.GetProperty("expectedCash").GetDecimal());
    }

    // --- Cash cut and closing with sales from the API ---

    [Fact]
    public async Task CutAndClosing_IncludeTheSalesRegisteredThroughTheApi()
    {
        var water = await Database.CreateProductAsync(name: "Agua", unitPrice: 15m, stockQuantity: 10);
        var bread = await Database.CreateProductAsync(name: "Pan", unitPrice: 5m, stockQuantity: 10);
        var (_, clerk) = await SignInAsync(UserRole.Clerk);
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        var shiftId = await OpenShiftAsync(clerk, 50m);
        await SellOkAsync(clerk, 45m, 50m, (water, 2), (bread, 3));
        await Database.ExecuteAsync("UPDATE products SET unit_price = 18 WHERE id = $1", water);
        await SellOkAsync(clerk, 18m, 20m, (water, 1));

        var cut = await admin.GetFromJsonAsync<JsonElement>($"/api/cash/cut?shiftId={shiftId}");
        var closing = await BodyOf(await clerk.PostAsJsonAsync($"/api/cash/shifts/{shiftId}/closing", new { countedCash = 113m }));

        Assert.Equal(63m, cut.GetProperty("total").GetDecimal());
        Assert.Equal([("Agua", 3L, 48m), ("Pan", 3L, 15m)], cut.GetProperty("products").EnumerateArray()
            .Select(p => (p.GetProperty("productName").GetString(), p.GetProperty("quantity").GetInt64(), p.GetProperty("amount").GetDecimal())));
        Assert.Equal((113m, "Balanced"), (closing.GetProperty("expectedCash").GetDecimal(), closing.GetProperty("result").GetString()));
    }

    // --- History and detail ---

    [Fact]
    public async Task List_SearchesFiltersAndOrders()
    {
        var productId = await Database.CreateProductAsync(unitPrice: 10m, stockQuantity: 20);
        var (adminUser, admin) = await SignInAsync(UserRole.Administrator);
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        await OpenShiftAsync(admin);
        var small = await SellOkAsync(admin, 10m, 10m, (productId, 1));
        var big = await SellOkAsync(clerk, 30m, 30m, (productId, 3));
        var from = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddHours(-1).ToString("O"));
        var oldEnd = Uri.EscapeDataString(new DateTimeOffset(2020, 1, 2, 0, 0, 0, TimeSpan.Zero).ToString("O"));

        var recent = await admin.GetFromJsonAsync<JsonElement>($"/api/sales?from={from}&userId={clerkUser.Id}");
        var byNumber = await admin.GetFromJsonAsync<JsonElement>($"/api/sales?search={small.GetProperty("saleNumber").GetString()}");
        var byTotal = await admin.GetFromJsonAsync<JsonElement>($"/api/sales?from={from}&orderBy=Total&orderDirection=Descending&pageSize=100");
        var old = await admin.GetFromJsonAsync<JsonElement>($"/api/sales?to={oldEnd}&userId={adminUser.Id}");

        var clerkSale = recent.GetProperty("items").EnumerateArray().Single();
        Assert.Equal(big.GetProperty("id").GetGuid(), clerkSale.GetProperty("id").GetGuid());
        Assert.Equal((3L, 30m, "Test User"), (clerkSale.GetProperty("itemCount").GetInt64(), clerkSale.GetProperty("total").GetDecimal(),
            clerkSale.GetProperty("userFullName").GetString()));
        Assert.Equal(small.GetProperty("id").GetGuid(), byNumber.GetProperty("items").EnumerateArray().Single().GetProperty("id").GetGuid());
        var ours = byTotal.GetProperty("items").EnumerateArray().Select(s => s.GetProperty("id").GetGuid())
            .Where(id => id == small.GetProperty("id").GetGuid() || id == big.GetProperty("id").GetGuid());
        Assert.Equal([big.GetProperty("id").GetGuid(), small.GetProperty("id").GetGuid()], ours);
        Assert.Equal(0, old.GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("orderBy=fecha")]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    [InlineData("from=2026-12-02T00:00:00Z&to=2026-12-01T00:00:00Z")]
    public async Task List_WithInvalidQuery_Returns400(string query)
    {
        var (_, admin) = await SignInAsync(UserRole.Administrator);

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"/api/sales?{query}")).StatusCode);
    }

    [Fact]
    public async Task Detail_ShowsItemsAndTheMovementsTheyGenerated_AndTheMovementLinksBack()
    {
        var productId = await Database.CreateProductAsync(name: "Cafe", unitPrice: 12.5m, stockQuantity: 4);
        var (adminUser, admin) = await SignInAsync(UserRole.Administrator);
        var shiftId = await OpenShiftAsync(admin);
        var created = await SellOkAsync(admin, 25m, 100m, (productId, 2));
        var saleId = created.GetProperty("id").GetGuid();

        var detail = await admin.GetFromJsonAsync<JsonElement>($"/api/sales/{saleId}");

        Assert.Equal((created.GetProperty("saleNumber").GetString(), adminUser.Id, shiftId, "Cash"),
            (detail.GetProperty("saleNumber").GetString(), detail.GetProperty("userId").GetInt32(),
             detail.GetProperty("cashShiftId").GetGuid(), detail.GetProperty("paymentMethod").GetString()));
        Assert.Equal((25m, 100m, 75m), (detail.GetProperty("total").GetDecimal(), detail.GetProperty("amountReceived").GetDecimal(),
            detail.GetProperty("change").GetDecimal()));
        var item = detail.GetProperty("items").EnumerateArray().Single();
        Assert.Equal(("Cafe", 2, 12.5m, 25m, 4, 2), (item.GetProperty("productName").GetString(), item.GetProperty("quantity").GetInt32(),
            item.GetProperty("price").GetDecimal(), item.GetProperty("subtotal").GetDecimal(),
            item.GetProperty("previousStock").GetInt32(), item.GetProperty("newStock").GetInt32()));

        var movement = await admin.GetFromJsonAsync<JsonElement>($"/api/inventory/movements/{item.GetProperty("stockMovementId").GetGuid()}");
        Assert.Equal(("Sale", saleId), (movement.GetProperty("type").GetString(), movement.GetProperty("saleId").GetGuid()));
    }

    [Fact]
    public async Task Detail_WhenMissing_Returns404()
    {
        var (_, admin) = await SignInAsync(UserRole.Administrator);

        var response = await admin.GetAsync($"/api/sales/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("sale.not_found", await CodeOf(response));
    }

    // --- Permissions ---

    [Fact]
    public async Task HistoryAndDetail_AsClerk_Return403()
    {
        var productId = await Database.CreateProductAsync(stockQuantity: 5);
        var (_, clerk) = await SignInAsync(UserRole.Clerk);
        await OpenShiftAsync(clerk);
        var saleId = (await SellOkAsync(clerk, 10m, 10m, (productId, 1))).GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.Forbidden, (await clerk.GetAsync("/api/sales")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await clerk.GetAsync($"/api/sales/{saleId}")).StatusCode);
    }

    [Fact]
    public async Task Sales_WithoutSession_Return401()
    {
        var response = await AnonymousClient().PostAsJsonAsync("/api/sales", new { });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
