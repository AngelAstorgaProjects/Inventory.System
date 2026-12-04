using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Inventory.System.Domain.Enums;
using Inventory.System.Tests.Integration.Infrastructure;

namespace Inventory.System.Tests.Integration.Cash;

// Only one shift can be open in the whole database, so every cash test lives in this class, and SalesTests
// joins its collection: xUnit runs the tests of one collection one after the other, and each test removes its shifts when it ends.
[Collection(Collection)]
public sealed class CashTests : IntegrationTest
{
    public const string Collection = "Cash shifts";

    private static async Task<string?> CodeOf(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    private static async Task<JsonElement> BodyOf(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private async Task<(TestUser User, HttpClient Client)> SignInAsync(UserRole role)
    {
        var user = await Database.CreateUserAsync(role: role);
        return (user, await SignedInClientAsync(user));
    }

    private static async Task<Guid> OpenAsync(HttpClient client, decimal openingBalance = 100m)
    {
        var response = await client.PostAsJsonAsync("/api/cash/shifts", new { openingBalance });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await BodyOf(response)).GetProperty("id").GetGuid();
    }

    private static Task<HttpResponseMessage> CloseAsync(HttpClient client, Guid shiftId, decimal countedCash) =>
        client.PostAsJsonAsync($"/api/cash/shifts/{shiftId}/closing", new { countedCash });

    private async Task<long> ClosingCountOf(Guid shiftId) =>
        (long)(await Database.ScalarAsync("SELECT COUNT(*) FROM cash_closings WHERE cash_shift_id = $1", shiftId))!;

    private async Task<long> OpenShiftCount() =>
        (long)(await Database.ScalarAsync(
            "SELECT COUNT(*) FROM cash_shifts s WHERE NOT EXISTS (SELECT 1 FROM cash_closings c WHERE c.cash_shift_id = s.id)"))!;

    // --- Open ---

    [Fact]
    public async Task Open_WithZeroBalance_AsClerk_IsTheOpenShift()
    {
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);

        var id = await OpenAsync(clerk, 0m);

        var open = await clerk.GetFromJsonAsync<JsonElement>("/api/cash/shifts/open");
        Assert.Equal(id, open.GetProperty("id").GetGuid());
        Assert.Equal(clerkUser.Id, open.GetProperty("openedByUserId").GetInt32());
        Assert.Equal("Test User", open.GetProperty("openedByFullName").GetString());
        Assert.Equal((0m, 0m, 0m), (open.GetProperty("openingBalance").GetDecimal(), open.GetProperty("cashSalesTotal").GetDecimal(),
            open.GetProperty("expectedCash").GetDecimal()));
        Assert.Equal("Open", open.GetProperty("status").GetString());
        Assert.True(open.GetProperty("openedAt").GetDateTimeOffset() > DateTimeOffset.UtcNow.AddMinutes(-5));
    }

    [Fact]
    public async Task Open_WhileAnotherIsOpen_Returns409()
    {
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        await OpenAsync(admin);

        var response = await admin.PostAsJsonAsync("/api/cash/shifts", new { openingBalance = 50m });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("cash.shift_already_open", await CodeOf(response));
    }

    [Fact]
    public async Task Openings_AtTheSameTime_OpenOnlyOneShift()
    {
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        var (_, clerk) = await SignInAsync(UserRole.Clerk);

        var responses = await Task.WhenAll(Enumerable.Range(0, 6)
            .Select(i => (i % 2 == 0 ? admin : clerk).PostAsJsonAsync("/api/cash/shifts", new { openingBalance = i })));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.All(responses.Where(response => response.StatusCode != HttpStatusCode.Created),
            response => Assert.Equal(HttpStatusCode.Conflict, response.StatusCode));
        Assert.Equal(1, await OpenShiftCount());
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"openingBalance":null}""")]
    [InlineData("""{"openingBalance":-1}""")]
    [InlineData("""{"openingBalance":"abc"}""")]
    [InlineData("""{"openingBalance":10.005}""")]
    [InlineData("""{"openingBalance":100000000}""")]
    public async Task Open_WithAnInvalidBalance_Returns400_AndOpensNothing(string body)
    {
        var (_, admin) = await SignInAsync(UserRole.Administrator);

        var response = await admin.PostAsync("/api/cash/shifts", new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, await OpenShiftCount());
    }

    // --- Open shift ---

    [Fact]
    public async Task GetOpen_WithoutAnOpenShift_Returns404()
    {
        var (_, clerk) = await SignInAsync(UserRole.Clerk);

        var response = await clerk.GetAsync("/api/cash/shifts/open");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("cash.no_open_shift", await CodeOf(response));
    }

    [Fact]
    public async Task GetOpen_WithSales_ShowsTheirCountTotalAndTheExpectedCash()
    {
        var productId = await Database.CreateProductAsync();
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        var id = await OpenAsync(clerk, 100m);
        await Database.CreateSaleAsync(id, clerkUser.Id, null, (productId, 2, 12.5m));
        await Database.CreateSaleAsync(id, clerkUser.Id, null, (productId, 1, 30m));

        var open = await clerk.GetFromJsonAsync<JsonElement>("/api/cash/shifts/open");

        Assert.Equal(2, open.GetProperty("salesCount").GetInt32());
        Assert.Equal((55m, 155m), (open.GetProperty("cashSalesTotal").GetDecimal(), open.GetProperty("expectedCash").GetDecimal()));
    }

    // --- Close ---

    [Theory]
    [InlineData(150, 0, "Balanced")]
    [InlineData(140.5, -9.5, "Shortage")]
    [InlineData(150.25, 0.25, "Surplus")]
    public async Task Close_ByTheClerkWhoOpenedIt_SavesTheClosing_AndReportsTheResult(decimal counted, decimal difference, string result)
    {
        var productId = await Database.CreateProductAsync();
        var (clerkUser, clerk) = await SignInAsync(UserRole.Clerk);
        var id = await OpenAsync(clerk, 100m);
        await Database.CreateSaleAsync(id, clerkUser.Id, null, (productId, 5, 10m));

        var response = await CloseAsync(clerk, id, counted);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var closing = await BodyOf(response);
        Assert.Equal((150m, counted, difference), (closing.GetProperty("expectedCash").GetDecimal(),
            closing.GetProperty("countedCash").GetDecimal(), closing.GetProperty("difference").GetDecimal()));
        Assert.Equal(result, closing.GetProperty("result").GetString());
        var stored = (decimal)(await Database.ScalarAsync(
            "SELECT counted_cash FROM cash_closings WHERE cash_shift_id = $1 AND user_id = $2", id, clerkUser.Id))!;
        Assert.Equal(counted, stored);
    }

    [Fact]
    public async Task Close_WithoutSales_ExpectsTheOpeningBalance_AndLeavesNoOpenShift()
    {
        var (_, clerk) = await SignInAsync(UserRole.Clerk);
        var id = await OpenAsync(clerk, 80m);

        var response = await CloseAsync(clerk, id, 80m);

        var closing = await BodyOf(response);
        Assert.Equal((80m, "Balanced"), (closing.GetProperty("expectedCash").GetDecimal(), closing.GetProperty("result").GetString()));
        Assert.Equal(HttpStatusCode.NotFound, (await clerk.GetAsync("/api/cash/shifts/open")).StatusCode);
    }

    [Fact]
    public async Task Close_ByAnAdministrator_ClosesAShiftOpenedByAClerk()
    {
        var (_, clerk) = await SignInAsync(UserRole.Clerk);
        var (adminUser, admin) = await SignInAsync(UserRole.Administrator);
        var id = await OpenAsync(clerk);

        var response = await CloseAsync(admin, id, 100m);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var detail = await admin.GetFromJsonAsync<JsonElement>($"/api/cash/shifts/{id}");
        Assert.Equal("Closed", detail.GetProperty("status").GetString());
        Assert.Equal("Test User", detail.GetProperty("closedByFullName").GetString());
        Assert.Equal(adminUser.Id, (int)(await Database.ScalarAsync("SELECT user_id FROM cash_closings WHERE cash_shift_id = $1", id))!);
    }

    [Fact]
    public async Task Close_ByAClerkWhoDidNotOpenIt_Returns403_AndSavesNothing()
    {
        var (_, owner) = await SignInAsync(UserRole.Clerk);
        var (_, other) = await SignInAsync(UserRole.Clerk);
        var id = await OpenAsync(owner);

        var response = await CloseAsync(other, id, 100m);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("cash.not_shift_owner", await CodeOf(response));
        Assert.Equal(0, await ClosingCountOf(id));
    }

    [Fact]
    public async Task Close_Twice_Returns409()
    {
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        var id = await OpenAsync(admin);
        await CloseAsync(admin, id, 100m);

        var response = await CloseAsync(admin, id, 90m);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("cash.shift_already_closed", await CodeOf(response));
        Assert.Equal(1, await ClosingCountOf(id));
    }

    [Fact]
    public async Task Closings_AtTheSameTime_SaveOnlyOne()
    {
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        var id = await OpenAsync(admin);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(i => CloseAsync(admin, id, 100m + i)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.All(responses.Where(response => response.StatusCode != HttpStatusCode.Created),
            response => Assert.Equal(HttpStatusCode.Conflict, response.StatusCode));
        Assert.Equal(1, await ClosingCountOf(id));
    }

    [Fact]
    public async Task Close_AMissingShift_Returns404()
    {
        var (_, admin) = await SignInAsync(UserRole.Administrator);

        var response = await CloseAsync(admin, Guid.NewGuid(), 1m);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("cash.shift_not_found", await CodeOf(response));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"countedCash":-0.01}""")]
    [InlineData("""{"countedCash":1.001}""")]
    public async Task Close_WithAnInvalidAmount_Returns400_AndSavesNothing(string body)
    {
        var (_, admin) = await SignInAsync(UserRole.Administrator);
        var id = await OpenAsync(admin);

        var response = await admin.PostAsync($"/api/cash/shifts/{id}/closing", new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, await ClosingCountOf(id));
    }

    // --- History and detail ---

    [Fact]
    public async Task List_FiltersByStatusAndOpeningDates_NewestFirst()
    {
        var (adminUser, admin) = await SignInAsync(UserRole.Administrator);
        // An old closed shift, outside the recent range
        var oldId = (Guid)(await Database.ScalarAsync(
            "INSERT INTO cash_shifts (opened_by_user_id, opening_balance, opened_at) VALUES ($1, 10, '2020-01-01T10:00:00Z') RETURNING id",
            adminUser.Id))!;
        await Database.ExecuteAsync(
            "INSERT INTO cash_closings (cash_shift_id, counted_cash, user_id, closed_at) VALUES ($1, 8, $2, '2020-01-01T18:00:00Z')",
            oldId, adminUser.Id);
        var closedId = await OpenAsync(admin, 20m);
        await CloseAsync(admin, closedId, 20m);
        var openId = await OpenAsync(admin, 30m);
        var from = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddHours(-1).ToString("O"));
        var old = Uri.EscapeDataString(new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero).ToString("O"));
        var oldEnd = Uri.EscapeDataString(new DateTimeOffset(2020, 1, 2, 0, 0, 0, TimeSpan.Zero).ToString("O"));

        var recent = await admin.GetFromJsonAsync<JsonElement>($"/api/cash/shifts?from={from}");
        var closed = await admin.GetFromJsonAsync<JsonElement>($"/api/cash/shifts?status=Closed&from={from}");
        var open = await admin.GetFromJsonAsync<JsonElement>("/api/cash/shifts?status=Open");
        var past = await admin.GetFromJsonAsync<JsonElement>($"/api/cash/shifts?from={old}&to={oldEnd}");

        Assert.Equal([openId, closedId], recent.GetProperty("items").EnumerateArray().Select(s => s.GetProperty("id").GetGuid()));
        Assert.Equal(closedId, closed.GetProperty("items").EnumerateArray().Single().GetProperty("id").GetGuid());
        Assert.Equal(openId, open.GetProperty("items").EnumerateArray().Single().GetProperty("id").GetGuid());
        var pastShift = past.GetProperty("items").EnumerateArray().Single(s => s.GetProperty("id").GetGuid() == oldId);
        Assert.Equal((10m, 8m, -2m), (pastShift.GetProperty("expectedCash").GetDecimal(), pastShift.GetProperty("countedCash").GetDecimal(),
            pastShift.GetProperty("difference").GetDecimal()));
        Assert.Equal("Shortage", pastShift.GetProperty("result").GetString());
    }

    [Theory]
    [InlineData("status=Abierto")]
    [InlineData("orderBy=fecha")]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    [InlineData("from=2026-12-02T00:00:00Z&to=2026-12-01T00:00:00Z")]
    public async Task List_WithInvalidQuery_Returns400(string query)
    {
        var (_, admin) = await SignInAsync(UserRole.Administrator);

        var response = await admin.GetAsync($"/api/cash/shifts?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WhenMissing_Returns404()
    {
        var (_, admin) = await SignInAsync(UserRole.Administrator);

        var response = await admin.GetAsync($"/api/cash/shifts/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("cash.shift_not_found", await CodeOf(response));
    }

    // --- Cut ---

    [Fact]
    public async Task Cut_OfAShift_SumsByProduct_WithThePricesOfEachSale()
    {
        var water = await Database.CreateProductAsync(name: "Agua", unitPrice: 15m);
        var bread = await Database.CreateProductAsync(name: "Pan", unitPrice: 5m);
        var (adminUser, admin) = await SignInAsync(UserRole.Administrator);
        var id = await OpenAsync(admin);
        await Database.CreateSaleAsync(id, adminUser.Id, null, (water, 2, 15m), (bread, 3, 5m));
        // The price changed between sales: the cut keeps the price of each one
        await Database.CreateSaleAsync(id, adminUser.Id, null, (water, 1, 18m));
        await Database.ExecuteAsync("UPDATE products SET unit_price = 99 WHERE id = $1", water);

        var cut = await admin.GetFromJsonAsync<JsonElement>($"/api/cash/cut?shiftId={id}");

        Assert.Equal(63m, cut.GetProperty("total").GetDecimal());
        var products = cut.GetProperty("products").EnumerateArray()
            .Select(p => (p.GetProperty("productName").GetString(), p.GetProperty("quantity").GetInt64(), p.GetProperty("amount").GetDecimal()));
        Assert.Equal([("Agua", 3L, 48m), ("Pan", 3L, 15m)], products);
    }

    [Fact]
    public async Task Cut_OfAPeriod_UsesTheSaleDates()
    {
        var productId = await Database.CreateProductAsync(name: "Cafe");
        var (adminUser, admin) = await SignInAsync(UserRole.Administrator);
        var id = await OpenAsync(admin);
        var day = new DateTimeOffset(2021, 3, 10, 0, 0, 0, TimeSpan.Zero);
        await Database.CreateSaleAsync(id, adminUser.Id, day.AddHours(12), (productId, 2, 20m));
        await Database.CreateSaleAsync(id, adminUser.Id, day.AddDays(1), (productId, 5, 20m));
        var from = Uri.EscapeDataString(day.ToString("O"));
        var to = Uri.EscapeDataString(day.AddDays(1).ToString("O"));

        var cut = await admin.GetFromJsonAsync<JsonElement>($"/api/cash/cut?from={from}&to={to}");

        var product = cut.GetProperty("products").EnumerateArray().Single(p => p.GetProperty("productId").GetInt32() == productId);
        Assert.Equal((2L, 40m), (product.GetProperty("quantity").GetInt64(), product.GetProperty("amount").GetDecimal()));
    }

    [Fact]
    public async Task Cut_OfAMissingShift_Returns404()
    {
        var (_, admin) = await SignInAsync(UserRole.Administrator);

        var response = await admin.GetAsync($"/api/cash/cut?shiftId={Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("from=2026-12-01T00:00:00Z")]
    [InlineData("shiftId=7b1c9a40-0f3e-4c55-9d7c-2b1f0e1d2c3a&from=2026-12-01T00:00:00Z&to=2026-12-02T00:00:00Z")]
    public async Task Cut_WithoutExactlyAShiftOrAPeriod_Returns400(string query)
    {
        var (_, admin) = await SignInAsync(UserRole.Administrator);

        var response = await admin.GetAsync($"/api/cash/cut?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // --- Permissions ---

    [Fact]
    public async Task HistoryDetailAndCut_AsClerk_Return403()
    {
        var (_, clerk) = await SignInAsync(UserRole.Clerk);
        var id = await OpenAsync(clerk);

        var responses = new[]
        {
            await clerk.GetAsync("/api/cash/shifts"),
            await clerk.GetAsync($"/api/cash/shifts/{id}"),
            await clerk.GetAsync($"/api/cash/cut?shiftId={id}")
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode));
    }

    [Fact]
    public async Task Cash_WithoutSession_Returns401()
    {
        var response = await AnonymousClient().GetAsync("/api/cash/shifts/open");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
