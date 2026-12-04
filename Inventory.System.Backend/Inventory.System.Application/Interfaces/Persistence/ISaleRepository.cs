using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.SaleModels;
using Inventory.System.Domain.Entities;

namespace Inventory.System.Application.Interfaces.Persistence;

public interface ISaleRepository
{
    // Call inside IUnitOfWork.ExecuteInTransactionAsync, after locking the shift and the products
    Task<CreatedSale> CreateSaleAsync(Sale sale);

    Task<Guid> CreateSaleItemAsync(Guid saleId, SaleItem item);

    Task<SaleDetail?> GetSaleByIdAsync(Guid id);

    Task<PaginationResult<SaleListItem>> GetPaginatedSalesAsync(SalePaginationFilters filters, CancellationToken ct);
}
