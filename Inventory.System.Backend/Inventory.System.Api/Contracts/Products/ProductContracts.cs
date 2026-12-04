using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.ProductModels;
using Inventory.System.Domain.Entities;

namespace Inventory.System.Api.Contracts.Products;

public record GetProductsQuery(
    [Range(1, int.MaxValue)] int Page = 1,
    [Range(1, 100)] int PageSize = 10,
    [MaxLength(100)] string? Search = null,
    bool? IsActive = null,
    ProductOrderBy? OrderBy = null,
    ListSortDirection? OrderDirection = null)
{
    public ProductPaginationFilters ToFilters() => new()
    {
        Page = Page,
        PageSize = PageSize,
        Search = Search,
        IsActive = IsActive,
        OrderBy = OrderBy,
        OrderDirection = OrderDirection
    };
}

public record SaveProductRequest(
    [Required, MaxLength(Product.NameMaxLength)] string Name,
    [property: JsonRequired] decimal UnitPrice,
    [Required, MaxLength(Product.BarcodeMaxLength)] string Barcode) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (UnitPrice < 0 || UnitPrice > Product.UnitPriceMax)
        {
            yield return new ValidationResult($"El precio debe estar entre 0 y {Product.UnitPriceMax:N2}.", [nameof(UnitPrice)]);
        }

        if (decimal.Round(UnitPrice, 2) != UnitPrice)
        {
            yield return new ValidationResult("El precio admite como máximo dos decimales.", [nameof(UnitPrice)]);
        }
    }

    public SaveProductCommand ToCommand() => new(Name, UnitPrice, Barcode);
}

public record SetProductStatusRequest([property: JsonRequired] bool IsActive);

public record CreatedProductResponse(int Id);
