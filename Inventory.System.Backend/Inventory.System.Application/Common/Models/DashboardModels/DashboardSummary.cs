namespace Inventory.System.Application.Common.Models.DashboardModels;

// Day is a calendar day in the time zone of the request
public record DailySales(DateOnly Day, long SalesCount, decimal Amount);

public record ProductStockSummary(long TotalCount, long ActiveCount, long LowStockCount);

public record LowStockProduct(int Id, string Name, int StockQuantity);

// Days goes from the oldest to today. LowStockProducts has only the first ones; Products.LowStockCount counts them all.
public record DashboardSummary(
    IReadOnlyList<DailySales> Days,
    ProductStockSummary Products,
    int LowStockMax,
    IReadOnlyList<LowStockProduct> LowStockProducts);
