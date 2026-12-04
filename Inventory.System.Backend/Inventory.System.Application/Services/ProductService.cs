using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.ProductModels;
using Inventory.System.Application.Common.Results;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Inventory.System.Application.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly ILogger<ProductService> _logger;

    public ProductService(
        IProductRepository productRepository,
        ILogger<ProductService> logger)
    {
        _productRepository = productRepository;
        _logger = logger;
    }

    public async Task<Result<ProductDetail>> GetProductByIdAsync(int id)
    {
        var product = await _productRepository.GetProductByIdAsync(id);

        if (product is null)
        {
            _logger.LogWarning("Product {ProductId} not found", id);
            return Result<ProductDetail>.Failure(ProductErrors.ProductNotFound);
        }

        return Result<ProductDetail>.Success(product);
    }

    public Task<PaginationResult<ProductListItem>> GetPaginatedProductsAsync(ProductPaginationFilters filters, CancellationToken ct) =>
        _productRepository.GetPaginatedProductsAsync(filters, ct);

    public async Task<Result<int>> CreateProductAsync(SaveProductCommand command)
    {
        var product = new Product(command.Name, command.UnitPrice, command.Barcode);

        var productId = await _productRepository.CreateProductAsync(product);

        if (productId is null)
        {
            _logger.LogWarning("Product not created: barcode already in use");
            return Result<int>.Failure(ProductErrors.BarcodeAlreadyExists);
        }

        _logger.LogInformation("Product {ProductId} created", productId.Value);
        return Result<int>.Success(productId.Value);
    }

    public async Task<Result> UpdateProductAsync(int id, SaveProductCommand command)
    {
        var product = new Product(id, command.Name, command.UnitPrice, command.Barcode);

        var result = await _productRepository.UpdateProductAsync(product);

        switch (result)
        {
            case UpdateProductResult.NotFound:
                _logger.LogWarning("Product {ProductId} not found for update", id);
                return Result.Failure(ProductErrors.ProductNotFound);
            case UpdateProductResult.BarcodeConflict:
                _logger.LogWarning("Product {ProductId} not updated: barcode already in use", id);
                return Result.Failure(ProductErrors.BarcodeAlreadyExists);
            default:
                _logger.LogInformation("Product {ProductId} updated", id);
                return Result.Success();
        }
    }

    public async Task<Result> SetProductIsActiveAsync(int id, bool isActive)
    {
        var found = await _productRepository.SetProductIsActiveAsync(id, isActive);

        if (!found)
        {
            _logger.LogWarning("Product {ProductId} not found for status change", id);
            return Result.Failure(ProductErrors.ProductNotFound);
        }

        _logger.LogInformation("Product {ProductId} status set to {IsActive}", id, isActive);
        return Result.Success();
    }
}
