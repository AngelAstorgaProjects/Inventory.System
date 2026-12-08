namespace Inventory.System.Application.Common.Models.StockCountModels;

// ActualStock is the stock the adjustment leaves; null resolves the difference without an adjustment
public record ResolutionLine(int ProductId, int? ActualStock);

public record ResolveStockCountCommand(Guid StockCountId, IReadOnlyList<ResolutionLine> Lines, string Reason);
