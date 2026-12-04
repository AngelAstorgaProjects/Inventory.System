using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.ProductModels;
using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Interfaces.Services;

public interface IProductService
{
    Task<Result<ProductDetail>> GetProductByIdAsync(int id);

    Task<PaginationResult<ProductListItem>> GetPaginatedProductsAsync(ProductPaginationFilters filters, CancellationToken ct);

    Task<Result<int>> CreateProductAsync(SaveProductCommand command);

    Task<Result> UpdateProductAsync(int id, SaveProductCommand command);

    Task<Result> SetProductIsActiveAsync(int id, bool isActive);
}
