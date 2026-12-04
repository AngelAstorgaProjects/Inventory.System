using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using Inventory.System.Api.Contracts.Products;
using Inventory.System.Application.Common.Enums;

namespace Inventory.System.Tests.Unit.Products;

// [Required] and [MaxLength] on record parameters run in MVC model binding; the integration tests cover them.
public sealed class ProductContractsTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    [Fact]
    public void SaveProductRequest_WithoutPrice_FailsToDeserialize()
    {
        Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<SaveProductRequest>("""{"name":"Agua","barcode":"123"}""", Web));
    }

    [Fact]
    public void SaveProductRequest_WithPrice_Deserializes()
    {
        var request = JsonSerializer.Deserialize<SaveProductRequest>("""{"name":"Agua","unitPrice":0,"barcode":"123"}""", Web);

        Assert.Equal(0m, request!.UnitPrice);
    }

    [Fact]
    public void SetProductStatusRequest_WithoutIsActive_FailsToDeserialize()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SetProductStatusRequest>("{}", Web));
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("100000000")]
    [InlineData("10.005")]
    public void SaveProductRequest_WithInvalidPrice_ReturnsAnError(string price)
    {
        var request = new SaveProductRequest("Agua", decimal.Parse(price, CultureInfo.InvariantCulture), "123");

        var errors = request.Validate(new ValidationContext(request)).ToList();

        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(SaveProductRequest.UnitPrice)));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("10.5")]
    [InlineData("99999999.99")]
    public void SaveProductRequest_WithValidPrice_HasNoErrors(string price)
    {
        var request = new SaveProductRequest("Agua", decimal.Parse(price, CultureInfo.InvariantCulture), "123");

        Assert.Empty(request.Validate(new ValidationContext(request)));
    }

    [Fact]
    public void SaveProductRequest_ToCommand_CopiesEveryField()
    {
        var command = new SaveProductRequest("Agua", 10m, "123").ToCommand();

        Assert.Equal(("Agua", 10m, "123"), (command.Name, command.UnitPrice, command.Barcode));
    }

    [Fact]
    public void GetProductsQuery_ToFilters_CopiesEveryField()
    {
        var filters = new GetProductsQuery(2, 20, "agua", false, ProductOrderBy.UnitPrice, ListSortDirection.Descending).ToFilters();

        Assert.Equal(2, filters.Page);
        Assert.Equal(20, filters.PageSize);
        Assert.Equal("agua", filters.Search);
        Assert.False(filters.IsActive);
        Assert.Equal(ProductOrderBy.UnitPrice, filters.OrderBy);
        Assert.Equal(ListSortDirection.Descending, filters.OrderDirection);
    }
}
