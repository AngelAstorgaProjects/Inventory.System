namespace Inventory.System.Application.Common.Models.StockCountModels;

public record StockCountDetail(
    Guid Id,
    string UserFullName,
    DateTimeOffset CreatedAt,
    IReadOnlyList<StockCountDetailItem> Items);

// Difference is counted minus expected stock. ResolvedAt is null while a difference is pending, and always when there is none.
// CurrentStock is the stock of the product now: it can differ from ExpectedStock if it moved after the count.
public record StockCountDetailItem(
    Guid Id,
    int ProductId,
    string ProductName,
    int ExpectedStock,
    int CountedStock,
    int Difference,
    int CurrentStock,
    DateTimeOffset? ResolvedAt,
    string? ResolvedByFullName,
    string? ResolutionReason,
    Guid? StockMovementId);
