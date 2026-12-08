namespace Inventory.System.Application.Common.Models.StockCountModels;

public record StockCountLine(int ProductId, int CountedStock);

public record RegisterStockCountCommand(IReadOnlyList<StockCountLine> Lines);
