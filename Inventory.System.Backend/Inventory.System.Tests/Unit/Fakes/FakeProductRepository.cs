using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.ProductModels;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Domain.Entities;

namespace Inventory.System.Tests.Unit.Fakes;

// Stands in for the database. Each test sets the situation (the product is missing, the barcode is taken)
// and the fake answers what the real SQL functions would answer in that situation.
public sealed class FakeProductRepository : IProductRepository
{
    public const int NewProductId = 7;

    public bool ProductExists { get; set; } = true;
    public bool BarcodeInUse { get; set; }
    public ProductDetail? StoredProduct { get; set; }

    public List<Product> Created { get; } = [];
    public List<Product> Updated { get; } = [];

    public Task<ProductDetail?> GetProductByIdAsync(int id) => Task.FromResult(StoredProduct);

    // Listing has no logic in the service; the integration tests cover it
    public Task<PaginationResult<ProductListItem>> GetPaginatedProductsAsync(ProductPaginationFilters filters, CancellationToken ct) =>
        throw new NotSupportedException();

    public Task<int?> CreateProductAsync(Product product)
    {
        Created.Add(product);
        return Task.FromResult(BarcodeInUse ? null : (int?)NewProductId);
    }

    public Task<UpdateProductResult> UpdateProductAsync(Product product)
    {
        Updated.Add(product);

        var result = !ProductExists ? UpdateProductResult.NotFound
            : BarcodeInUse ? UpdateProductResult.BarcodeConflict
            : UpdateProductResult.Updated;
        return Task.FromResult(result);
    }

    public Task<bool> SetProductIsActiveAsync(int id, bool isActive) => Task.FromResult(ProductExists);
}
