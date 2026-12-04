using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.SaleModels;
using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Interfaces.Services;

public interface ISaleService
{
    // In the open shift, whoever opened it
    Task<Result<RegisteredSale>> RegisterSaleAsync(RegisterSaleCommand command, int currentUserId);

    Task<Result<SaleDetail>> GetSaleByIdAsync(Guid id);

    Task<PaginationResult<SaleListItem>> GetPaginatedSalesAsync(SalePaginationFilters filters, CancellationToken ct);
}
