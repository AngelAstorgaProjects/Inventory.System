using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventory.System.Api.Contracts.Sales;

namespace Inventory.System.Tests.Unit.Sales;

// Attributes on record parameters run in MVC model binding; the integration tests cover them.
public sealed class SaleContractsTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private static List<ValidationResult> Errors(IValidatableObject request) =>
        request.Validate(new ValidationContext(request)).ToList();

    private static RegisterSaleRequest Request(decimal expectedTotal = 10m, decimal amountReceived = 10m, params SaleItemRequest[] items) =>
        new(Guid.NewGuid(), items.Length == 0 ? [new SaleItemRequest(1, 1)] : items, expectedTotal, amountReceived);

    [Theory]
    [InlineData("""{"id":"0a0f5b4e-5d55-4c1d-9a0e-3f6f3f1f2a10","items":[{"productId":1,"quantity":1}],"expectedTotal":10}""")]
    [InlineData("""{"id":"0a0f5b4e-5d55-4c1d-9a0e-3f6f3f1f2a10","items":[{"productId":1,"quantity":1}],"amountReceived":10}""")]
    [InlineData("""{"id":"0a0f5b4e-5d55-4c1d-9a0e-3f6f3f1f2a10","items":[{"productId":1}],"expectedTotal":10,"amountReceived":10}""")]
    [InlineData("""{"items":[{"productId":1,"quantity":1}],"expectedTotal":10,"amountReceived":10}""")]
    public void RegisterSaleRequest_WithoutARequiredValue_FailsToDeserialize(string json)
    {
        // An empty amount is not $0.00
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<RegisterSaleRequest>(json, Web));
    }

    [Fact]
    public void RegisterSaleRequest_Valid_HasNoErrors_AndMapsToTheCommand()
    {
        var request = Request(25.5m, 30m, new SaleItemRequest(1, 2), new SaleItemRequest(2, 1));

        Assert.Empty(Errors(request));
        var command = request.ToCommand();
        Assert.Equal((request.Id, 25.5m, 30m, 2), (command.Id, command.ExpectedTotal, command.AmountReceived, command.Lines.Count));
    }

    [Fact]
    public void RegisterSaleRequest_WithARepeatedProduct_ReturnsAnError()
    {
        Assert.Single(Errors(Request(items: [new SaleItemRequest(1, 1), new SaleItemRequest(1, 2)])));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1.001)]
    [InlineData(100_000_000)]
    public void RegisterSaleRequest_WithAnInvalidAmount_ReturnsAnError(decimal amount)
    {
        Assert.Single(Errors(Request(amountReceived: amount)));
        Assert.Single(Errors(Request(expectedTotal: amount)));
    }

    [Fact]
    public void GetSalesQuery_WithFromAfterTo_ReturnsAnError()
    {
        Assert.Single(Errors(new GetSalesQuery(From: DateTimeOffset.UtcNow, To: DateTimeOffset.UtcNow.AddDays(-1))));
    }
}
