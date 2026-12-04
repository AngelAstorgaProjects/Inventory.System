using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.SaleModels;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Domain.Entities;

namespace Inventory.System.Tests.Unit.Fakes;

// Stands in for the database; writes go to the log shared with the cash and inventory fakes
public sealed class FakeSaleRepository(List<string> log) : ISaleRepository
{
    public Guid SaleId { get; } = Guid.NewGuid();
    public List<Sale> Created { get; } = [];
    public List<SaleItem> CreatedItems { get; } = [];
    public SaleDetail? StoredSale { get; set; }

    public Task<CreatedSale> CreateSaleAsync(Sale sale)
    {
        log.Add("sale");
        Created.Add(sale);
        return Task.FromResult(new CreatedSale(SaleId, "V-00000001"));
    }

    public Task<Guid> CreateSaleItemAsync(Guid saleId, SaleItem item)
    {
        log.Add($"item:{item.ProductId}");
        CreatedItems.Add(item);
        return Task.FromResult(Guid.NewGuid());
    }

    public Task<SaleDetail?> GetSaleByIdAsync(Guid id) => Task.FromResult(StoredSale);

    // Listing has no logic in the service; the integration tests cover it
    public Task<PaginationResult<SaleListItem>> GetPaginatedSalesAsync(SalePaginationFilters filters, CancellationToken ct) =>
        throw new NotSupportedException();
}
