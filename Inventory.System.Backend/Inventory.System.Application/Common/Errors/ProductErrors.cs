using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Common.Errors;

public static class ProductErrors
{
    public static readonly Error BarcodeAlreadyExists =
        new("product.barcode_already_exists", "El código de barras ya existe.", ErrorType.Conflict);

    public static readonly Error ProductNotFound =
        new("product.not_found", "El producto no se encontró.", ErrorType.NotFound);
}
