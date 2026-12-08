namespace Inventory.System.Application.Common.Models.StockCountModels;

public record StockCountListItem(
    Guid Id,
    string UserFullName,
    DateTimeOffset CreatedAt,
    int ProductsCount,
    int DifferencesCount,
    int PendingCount);
