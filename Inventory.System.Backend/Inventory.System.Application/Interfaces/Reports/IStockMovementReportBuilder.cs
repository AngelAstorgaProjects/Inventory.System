using Inventory.System.Application.Common.Models.InventoryModels;

namespace Inventory.System.Application.Interfaces.Reports;

public interface IStockMovementReportBuilder
{
    // The content of an .xlsx file. generatedBy is the full name of the user who asked for it.
    byte[] Build(StockMovementReportFilters filters, string generatedBy, IReadOnlyList<StockMovementReportRow> rows);
}
