using ClosedXML.Excel;
using Inventory.System.Application.Common.Models.InventoryModels;
using Inventory.System.Domain.Enums;
using Inventory.System.Infrastructure.Services;

namespace Inventory.System.Tests.Unit.Inventory;

public sealed class ExcelStockMovementReportBuilderTests
{
    private static IXLWorksheet Build(params StockMovementReportRow[] rows)
    {
        var filters = new StockMovementReportFilters(null, null, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddDays(1), TimeZoneInfo.Utc);
        return new XLWorkbook(new MemoryStream(new ExcelStockMovementReportBuilder().Build(filters, "Ana López", rows))).Worksheet(1);
    }

    private static StockMovementReportRow Row(StockMovementType type = StockMovementType.Entry, string product = "Agua", string? reason = null) =>
        new(DateTimeOffset.UnixEpoch, product, "0075", type, 1, 0, 1, reason, "Test User", null, null);

    // Fails when a type is added to the enum without its label
    [Fact]
    public void EveryMovementType_HasItsOwnLabel()
    {
        var types = Enum.GetValues<StockMovementType>();

        var sheet = Build(types.Select(type => Row(type)).ToArray());

        Assert.Equal(types.Length, types.Select((_, i) => sheet.Cell(8 + i, 4).GetString()).Distinct().Count());
    }

    [Fact]
    public void Text_IsNeverAFormulaOrANumber_AndAcceptsControlCharacters()
    {
        var sheet = Build(Row(product: "=1+1", reason: "+cmd\u0001"));

        Assert.False(sheet.Cell("B8").HasFormula);
        Assert.Equal("=1+1", sheet.Cell("B8").GetString());
        Assert.Equal("+cmd\u0001", sheet.Cell("H8").GetString());
        Assert.Equal((XLDataType.Text, "0075"), (sheet.Cell("C8").DataType, sheet.Cell("C8").GetString()));
    }

    [Fact]
    public void WithoutMovements_HasOnlyTheHeaders()
    {
        Assert.Equal(7, Build().LastRowUsed()!.RowNumber());
    }
}
