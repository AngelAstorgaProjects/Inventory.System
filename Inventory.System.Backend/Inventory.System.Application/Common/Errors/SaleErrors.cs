using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Common.Errors;

public static class SaleErrors
{
    // Same code as CashErrors.NoOpenShift, but a conflict: the sale cannot be saved in the current state of the register
    public static readonly Error NoOpenShift =
        new("cash.no_open_shift", "No hay un turno de caja abierto. Abre uno en Caja para vender.", ErrorType.Conflict);

    public static readonly Error TotalChanged =
        new("sale.total_changed", "El precio de un producto cambió y el total ya no es el mostrado. Revisa la venta y confírmala de nuevo.", ErrorType.Conflict);

    public static readonly Error AmountReceivedTooLow =
        new("sale.amount_received_too_low", "El importe recibido no cubre el total de la venta.", ErrorType.Conflict);

    public static readonly Error IdAlreadyUsed =
        new("sale.id_already_used", "Esta venta ya se registró con otros datos. Revisa el historial antes de cobrar de nuevo.", ErrorType.Conflict);

    public static readonly Error NotSeller =
        new("sale.not_seller", "Solo quien hizo la venta o un administrador puede sincronizarla.", ErrorType.Forbidden);

    public static readonly Error NoScanListener =
        new("sale.no_scan_listener", "Ninguna computadora está recibiendo. Abre Ventas en la computadora con tu usuario y un turno de caja abierto.", ErrorType.Conflict);

    public static readonly Error SaleNotFound =
        new("sale.not_found", "La venta no se encontró.", ErrorType.NotFound);

    public static Error ProductInactive(string productName) =>
        new("sale.product_inactive", $"{productName} está inactivo y no se puede vender.", ErrorType.Conflict);

    public static Error InsufficientStock(string productName, int available) =>
        new("sale.insufficient_stock", $"No hay existencias suficientes de {productName}: quedan {Math.Max(available, 0)} uds.", ErrorType.Conflict);
}
