using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventory.System.Api.Contracts.Inventory;
using Inventory.System.Application.Common.Enums;
using Inventory.System.Domain.Enums;

namespace Inventory.System.Tests.Unit.Inventory;

// Attributes on record parameters run in MVC model binding; the integration tests cover them.
public sealed class InventoryContractsTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private static List<ValidationResult> Errors(IValidatableObject request) =>
        request.Validate(new ValidationContext(request)).ToList();

    [Theory]
    [InlineData("""{"quantity":1}""")]
    [InlineData("""{"productId":1}""")]
    public void EntryLineRequest_WithoutAField_FailsToDeserialize(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<EntryLineRequest>(json, Web));
    }

    [Theory]
    [InlineData("""{"actualStock":1,"reason":"x"}""")]
    [InlineData("""{"productId":1,"reason":"x"}""")]
    public void AdjustStockRequest_WithoutAField_FailsToDeserialize(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<AdjustStockRequest>(json, Web));
    }

    [Fact]
    public void RegisterEntryRequest_WithARepeatedProduct_ReturnsAnError()
    {
        var request = new RegisterEntryRequest([new EntryLineRequest(1, 2), new EntryLineRequest(1, 3)]);

        Assert.Contains(Errors(request), e => e.MemberNames.Contains(nameof(RegisterEntryRequest.Lines)));
    }

    [Fact]
    public void RegisterEntryRequest_WithANullLine_ReturnsAnError()
    {
        var request = new RegisterEntryRequest([new EntryLineRequest(1, 2), null!]);

        Assert.Contains(Errors(request), e => e.MemberNames.Contains(nameof(RegisterEntryRequest.Lines)));
    }

    [Fact]
    public void RegisterEntryRequest_WithDifferentProducts_HasNoErrors()
    {
        Assert.Empty(Errors(new RegisterEntryRequest([new EntryLineRequest(1, 2), new EntryLineRequest(2, 3)])));
    }

    [Fact]
    public void RegisterEntryRequest_ToCommand_CopiesEveryLineInOrder()
    {
        var command = new RegisterEntryRequest([new EntryLineRequest(2, 3), new EntryLineRequest(1, 5)], "Compra").ToCommand();

        Assert.Equal([(2, 3), (1, 5)], command.Lines.Select(line => (line.ProductId, line.Quantity)));
        Assert.Equal("Compra", command.Reason);
    }

    [Fact]
    public void AdjustStockRequest_ToCommand_CopiesEveryField()
    {
        var command = new AdjustStockRequest(4, 0, "Merma").ToCommand();

        Assert.Equal((4, 0, "Merma"), (command.ProductId, command.ActualStock, command.Reason));
    }

    [Fact]
    public void GetStockMovementsQuery_WithFromAfterTo_ReturnsAnError()
    {
        var query = new GetStockMovementsQuery(From: DateTimeOffset.UnixEpoch.AddDays(1), To: DateTimeOffset.UnixEpoch);

        Assert.NotEmpty(Errors(query));
    }

    [Fact]
    public void GetStockMovementsQuery_ToFilters_CopiesEveryField()
    {
        var from = DateTimeOffset.UnixEpoch;
        var to = from.AddDays(1);
        var filters = new GetStockMovementsQuery(2, 20, "agua", StockMovementType.Adjustment, from, to,
            StockMovementOrderBy.ProductName, ListSortDirection.Descending).ToFilters();

        Assert.Equal((2, 20, "agua"), (filters.Page, filters.PageSize, filters.Search));
        Assert.Equal(StockMovementType.Adjustment, filters.Type);
        Assert.Equal((from, to), (filters.From, filters.To));
        Assert.Equal(StockMovementOrderBy.ProductName, filters.OrderBy);
        Assert.Equal(ListSortDirection.Descending, filters.OrderDirection);
        Assert.Empty(Errors(new GetStockMovementsQuery(From: from, To: to)));
    }
}
