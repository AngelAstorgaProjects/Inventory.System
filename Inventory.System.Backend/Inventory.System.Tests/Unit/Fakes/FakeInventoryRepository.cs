using Inventory.System.Application.Common.Models.InventoryModels;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;

namespace Inventory.System.Tests.Unit.Fakes;

// Stands in for the database: tests add the products that exist, and the fake answers
// what the inventory SQL functions would answer.
public sealed class FakeInventoryRepository : IInventoryRepository
{
    public Dictionary<int, LockedProductStock> Products { get; } = [];
    public StockMovementDetail? StoredMovement { get; set; }
    // How many movements match the report
    public int ReportRows { get; set; }

    public List<IReadOnlyCollection<int>> Locked { get; } = [];
    public List<StockMovement> Created { get; } = [];
    // Every write in order: "stock:<productId>" or "movement:<productId>"
    public List<string> Writes { get; } = [];
    // Simulates a stock that changed without a lock: update_product_stock answers FALSE
    public bool StockChanged { get; set; }
    // Optional log shared with other fakes, to check the order of calls across repositories
    public List<string>? Log { get; init; }

    public void AddProduct(int id, int stock, bool isActive = true, decimal unitPrice = 10m) =>
        Products[id] = new LockedProductStock(id, $"Producto {id}", unitPrice, stock, isActive);

    public Task<IReadOnlyList<LockedProductStock>> LockProductsStockAsync(IReadOnlyCollection<int> productIds)
    {
        Locked.Add(productIds);
        Log?.Add("lock-products");
        IReadOnlyList<LockedProductStock> found = productIds.Where(Products.ContainsKey).Select(id => Products[id]).ToList();
        return Task.FromResult(found);
    }

    public Task<bool> UpdateProductStockAsync(StockMovement movement)
    {
        Writes.Add($"stock:{movement.ProductId}");
        Log?.Add($"stock:{movement.ProductId}");
        return Task.FromResult(!StockChanged);
    }

    public Task<Guid> CreateStockMovementAsync(StockMovement movement)
    {
        Writes.Add($"movement:{movement.ProductId}");
        Log?.Add($"movement:{movement.ProductId}");
        Created.Add(movement);
        return Task.FromResult(Guid.NewGuid());
    }

    public Task<StockMovementDetail?> GetStockMovementByIdAsync(Guid id) => Task.FromResult(StoredMovement);

    // Listing has no logic in the service; the integration tests cover it
    public Task<PaginationResult<StockMovementListItem>> GetPaginatedStockMovementsAsync(StockMovementPaginationFilters filters, CancellationToken ct) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<StockMovementReportRow>> GetStockMovementsReportAsync(StockMovementReportFilters filters, int limit, CancellationToken ct)
    {
        var row = new StockMovementReportRow(DateTimeOffset.UnixEpoch, "Agua", "750", StockMovementType.Entry, 1, 0, 1, null, "Test User", null, null);
        return Task.FromResult<IReadOnlyList<StockMovementReportRow>>(Enumerable.Repeat(row, Math.Min(ReportRows, limit)).ToList());
    }
}
