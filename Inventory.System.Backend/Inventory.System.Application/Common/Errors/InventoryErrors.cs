using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Common.Errors;

public static class InventoryErrors
{
    public static Error ProductInactive(string productName) =>
        new("inventory.product_inactive", $"{productName} está inactivo. Actívalo antes de cambiar sus existencias.", ErrorType.Conflict);

    public static Error AdjustmentWithoutChange(string productName) =>
        new("inventory.adjustment_without_change", $"La cantidad real de {productName} es igual a las existencias registradas.", ErrorType.Conflict);

    public static readonly Error MovementNotFound =
        new("inventory.movement_not_found", "El movimiento no se encontró.", ErrorType.NotFound);

    public static readonly Error ReportTooLarge =
        new("inventory.report_too_large", "El periodo tiene demasiados movimientos. Elige uno más corto.", ErrorType.Validation);
}
