using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Common.Errors;

public static class InventoryErrors
{
    public static readonly Error ProductInactive =
        new("inventory.product_inactive", "El producto está inactivo. Actívalo antes de cambiar sus existencias.", ErrorType.Conflict);

    public static readonly Error AdjustmentWithoutChange =
        new("inventory.adjustment_without_change", "La cantidad real es igual a las existencias registradas.", ErrorType.Conflict);

    public static readonly Error MovementNotFound =
        new("inventory.movement_not_found", "El movimiento no se encontró.", ErrorType.NotFound);
}
