using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Common.Errors;

public static class StockCountErrors
{
    public static readonly Error CashShiftOpen =
        new("stock_count.cash_shift_open", "Hay un turno de caja abierto. Cierra la caja antes de hacer el conteo.", ErrorType.Conflict);

    public static readonly Error StockCountNotFound =
        new("stock_count.not_found", "El conteo no se encontró.", ErrorType.NotFound);

    public static readonly Error ProductNotCounted =
        new("stock_count.product_not_counted", "El producto no forma parte del conteo.", ErrorType.NotFound);

    public static Error ProductInactive(string productName) =>
        new("stock_count.product_inactive", $"{productName} está inactivo y no se puede contar.", ErrorType.Conflict);

    public static Error NoPendingDifference(string productName) =>
        new("stock_count.no_pending_difference", $"{productName} no tiene una diferencia pendiente en este conteo.", ErrorType.Conflict);
}
