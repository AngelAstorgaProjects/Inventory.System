using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Inventory.System.Domain.Entities;
using Inventory.System.Tests.Integration.Infrastructure;

namespace Inventory.System.Tests.Integration.Products;

public sealed class ProductsTests : IntegrationTest
{
    // --- Create ---

    [Fact]
    public async Task Create_AsAdmin_Returns201_WithZeroStock()
    {
        var admin = await AdminClientAsync();
        var barcode = Database.NewBarcode();

        var response = await admin.PostAsJsonAsync("/api/products", new { name = " Agua 1L ", unitPrice = 12.50m, barcode });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        Assert.Equal($"/api/products/{id}", response.Headers.Location?.AbsolutePath);

        var detail = await admin.GetFromJsonAsync<JsonElement>($"/api/products/{id}");
        Assert.Equal("Agua 1L", detail.GetProperty("name").GetString());
        Assert.Equal(12.50m, detail.GetProperty("unitPrice").GetDecimal());
        Assert.Equal(0, detail.GetProperty("stockQuantity").GetInt32());
        Assert.True(detail.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Create_WithBarcodeInUse_Returns409()
    {
        var admin = await AdminClientAsync();
        var barcode = Database.NewBarcode();
        await admin.PostAsJsonAsync("/api/products", new { name = "Agua", unitPrice = 10m, barcode });

        var response = await admin.PostAsJsonAsync("/api/products", new { name = "Otra", unitPrice = 5m, barcode });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("product.barcode_already_exists", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    public static TheoryData<object> InvalidBodies => new()
    {
        new { name = "", unitPrice = 10m, barcode = "x" },
        new { name = "   ", unitPrice = 10m, barcode = "x" },
        new { name = new string('a', Product.NameMaxLength + 1), unitPrice = 10m, barcode = "x" },
        new { name = "Agua", unitPrice = 10m, barcode = new string('1', Product.BarcodeMaxLength + 1) },
        new { name = "Agua", unitPrice = -1m, barcode = "x" },
        new { name = "Agua", unitPrice = 10.005m, barcode = "x" },
        new { name = "Agua", unitPrice = Product.UnitPriceMax + 1, barcode = "x" },
        new { name = "Agua", barcode = "x" },
        new { unitPrice = 10m, barcode = "x" }
    };

    [Theory]
    [MemberData(nameof(InvalidBodies))]
    public async Task Create_WithInvalidData_Returns400(object body)
    {
        var admin = await AdminClientAsync();

        var response = await admin.PostAsJsonAsync("/api/products", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_AsClerk_Returns403()
    {
        var clerk = await ClerkClientAsync();

        var response = await clerk.PostAsJsonAsync("/api/products", new { name = "Agua", unitPrice = 10m, barcode = Database.NewBarcode() });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Products_WithoutSession_Return401()
    {
        var response = await AnonymousClient().GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // --- Read ---

    [Fact]
    public async Task GetById_AsClerk_ReturnsDetail()
    {
        var id = await Database.CreateProductAsync(name: "Refresco", unitPrice: 18m, stockQuantity: 4);
        var clerk = await ClerkClientAsync();

        var response = await clerk.GetAsync($"/api/products/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var detail = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Refresco", detail.GetProperty("name").GetString());
        Assert.Equal(4, detail.GetProperty("stockQuantity").GetInt32());
    }

    [Fact]
    public async Task GetById_WhenMissing_Returns404()
    {
        var clerk = await ClerkClientAsync();

        var response = await clerk.GetAsync("/api/products/0");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("product.not_found", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task List_FiltersBySearchAndStatus_AndOrdersByPrice()
    {
        // A unique name keeps rows from other tests out of the result
        var name = "lista-" + Guid.NewGuid().ToString("N")[..8];
        var cheap = await Database.CreateProductAsync(name: name + " barato", unitPrice: 5m);
        var expensive = await Database.CreateProductAsync(name: name + " caro", unitPrice: 50m);
        await Database.CreateProductAsync(name: name + " inactivo", isActive: false);
        var clerk = await ClerkClientAsync();

        var page = await clerk.GetFromJsonAsync<JsonElement>(
            $"/api/products?search={name}&isActive=true&orderBy=UnitPrice&orderDirection=Descending");

        var ids = page.GetProperty("items").EnumerateArray().Select(p => p.GetProperty("id").GetInt32()).ToList();
        Assert.Equal([expensive, cheap], ids);
        Assert.Equal(2, page.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task List_SearchesByBarcode_AndPaginates()
    {
        var name = "pagina-" + Guid.NewGuid().ToString("N")[..8];
        for (var i = 0; i < 3; i++)
        {
            await Database.CreateProductAsync(name: $"{name} {i}");
        }
        var clerk = await ClerkClientAsync();

        var page = await clerk.GetFromJsonAsync<JsonElement>($"/api/products?search={name}&page=2&pageSize=2");

        Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal(3, page.GetProperty("total").GetInt32());
        Assert.Equal(2, page.GetProperty("page").GetInt32());
    }

    [Fact]
    public async Task List_TreatsWildcardsLiterally()
    {
        var name = "comodin-" + Guid.NewGuid().ToString("N")[..8];
        await Database.CreateProductAsync(name: name);
        var clerk = await ClerkClientAsync();

        var page = await clerk.GetFromJsonAsync<JsonElement>($"/api/products?search={name}%25");

        Assert.Equal(0, page.GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("orderBy=precio")]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    public async Task List_WithInvalidQuery_Returns400(string query)
    {
        var clerk = await ClerkClientAsync();

        var response = await clerk.GetAsync($"/api/products?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // --- Update ---

    [Fact]
    public async Task Update_AsAdmin_ChangesData_AndKeepsStock()
    {
        var id = await Database.CreateProductAsync(stockQuantity: 7);
        var admin = await AdminClientAsync();
        var barcode = Database.NewBarcode();

        var response = await admin.PutAsJsonAsync($"/api/products/{id}", new { name = "Nuevo nombre", unitPrice = 20m, barcode });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var detail = await admin.GetFromJsonAsync<JsonElement>($"/api/products/{id}");
        Assert.Equal("Nuevo nombre", detail.GetProperty("name").GetString());
        Assert.Equal(20m, detail.GetProperty("unitPrice").GetDecimal());
        Assert.Equal(barcode, detail.GetProperty("barcode").GetString());
        Assert.Equal(7, detail.GetProperty("stockQuantity").GetInt32());
    }

    [Fact]
    public async Task Update_WithBarcodeOfAnotherProduct_Returns409()
    {
        var id = await Database.CreateProductAsync();
        var otherId = await Database.CreateProductAsync();
        var otherBarcode = (string)(await Database.ScalarAsync("SELECT barcode FROM products WHERE id = $1", otherId))!;
        var admin = await AdminClientAsync();

        var response = await admin.PutAsJsonAsync($"/api/products/{id}", new { name = "Agua", unitPrice = 10m, barcode = otherBarcode });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Update_WhenMissing_Returns404()
    {
        var admin = await AdminClientAsync();

        var response = await admin.PutAsJsonAsync("/api/products/0", new { name = "Agua", unitPrice = 10m, barcode = Database.NewBarcode() });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_AsClerk_Returns403()
    {
        var id = await Database.CreateProductAsync();
        var clerk = await ClerkClientAsync();

        var response = await clerk.PutAsJsonAsync($"/api/products/{id}", new { name = "Agua", unitPrice = 10m, barcode = Database.NewBarcode() });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // --- Status ---

    [Fact]
    public async Task SetStatus_AsAdmin_DeactivatesAndReactivates()
    {
        var id = await Database.CreateProductAsync(stockQuantity: 3);
        var admin = await AdminClientAsync();

        var off = await admin.PatchAsJsonAsync($"/api/products/{id}/status", new { isActive = false });
        var afterOff = await admin.GetFromJsonAsync<JsonElement>($"/api/products/{id}");
        var on = await admin.PatchAsJsonAsync($"/api/products/{id}/status", new { isActive = true });
        var afterOn = await admin.GetFromJsonAsync<JsonElement>($"/api/products/{id}");

        Assert.Equal(HttpStatusCode.NoContent, off.StatusCode);
        Assert.False(afterOff.GetProperty("isActive").GetBoolean());
        Assert.Equal(HttpStatusCode.NoContent, on.StatusCode);
        Assert.True(afterOn.GetProperty("isActive").GetBoolean());
        Assert.Equal(3, afterOn.GetProperty("stockQuantity").GetInt32());
    }

    [Fact]
    public async Task SetStatus_Twice_KeepsTheRequestedValue()
    {
        var id = await Database.CreateProductAsync();
        var admin = await AdminClientAsync();

        await admin.PatchAsJsonAsync($"/api/products/{id}/status", new { isActive = false });
        await admin.PatchAsJsonAsync($"/api/products/{id}/status", new { isActive = false });

        Assert.False((bool)(await Database.ScalarAsync("SELECT is_active FROM products WHERE id = $1", id))!);
    }

    [Fact]
    public async Task SetStatus_WithoutIsActive_Returns400()
    {
        var id = await Database.CreateProductAsync();
        var admin = await AdminClientAsync();

        var response = await admin.PatchAsJsonAsync($"/api/products/{id}/status", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SetStatus_WhenMissing_Returns404()
    {
        var admin = await AdminClientAsync();

        var response = await admin.PatchAsJsonAsync("/api/products/0/status", new { isActive = false });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SetStatus_AsClerk_Returns403()
    {
        var id = await Database.CreateProductAsync();
        var clerk = await ClerkClientAsync();

        var response = await clerk.PatchAsJsonAsync($"/api/products/{id}/status", new { isActive = false });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
