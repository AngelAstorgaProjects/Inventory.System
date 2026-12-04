using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.ProductModels;
using Inventory.System.Domain.Entities;

namespace Inventory.System.Application.Interfaces.Persistence;

public interface IProductRepository
{
    Task<ProductDetail?> GetProductByIdAsync(int id);

    Task<PaginationResult<ProductListItem>> GetPaginatedProductsAsync(ProductPaginationFilters filters, CancellationToken ct);

    Task<int?> CreateProductAsync(Product product);

    Task<UpdateProductResult> UpdateProductAsync(Product product);

    Task<bool> SetProductIsActiveAsync(int id, bool isActive);
}
