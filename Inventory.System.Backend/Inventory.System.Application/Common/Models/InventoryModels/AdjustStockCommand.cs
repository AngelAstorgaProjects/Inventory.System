namespace Inventory.System.Application.Common.Models.InventoryModels;

public record AdjustmentLine(int ProductId, int ActualStock);

// IsResolution marks the adjustment that resolves the differences of a stock count
public record AdjustStockCommand(IReadOnlyList<AdjustmentLine> Lines, string Reason, bool IsResolution = false);
