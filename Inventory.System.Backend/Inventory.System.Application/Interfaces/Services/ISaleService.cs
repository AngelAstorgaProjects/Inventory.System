using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.SaleModels;
using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Interfaces.Services;

public interface ISaleService
{
    // In the open shift, whoever opened it
    Task<Result<RegisteredSale>> RegisterSaleAsync(RegisterSaleCommand command, int currentUserId);

    // A sale already charged without a connection. It is registered even if its shift closed, a price changed or the stock ran out
    Task<Result<RegisteredSale>> RegisterOfflineSaleAsync(RegisterOfflineSaleCommand command, int currentUserId, bool isAdministrator);

    Task<Result<SaleDetail>> GetSaleByIdAsync(Guid id);

    Task<PaginationResult<SaleListItem>> GetPaginatedSalesAsync(SalePaginationFilters filters, CancellationToken ct);
}
