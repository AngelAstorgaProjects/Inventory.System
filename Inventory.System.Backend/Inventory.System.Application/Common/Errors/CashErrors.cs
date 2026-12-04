using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Common.Errors;

public static class CashErrors
{
    public static readonly Error ShiftAlreadyOpen =
        new("cash.shift_already_open", "Ya hay un turno de caja abierto. Ciérralo antes de abrir otro.", ErrorType.Conflict);

    public static readonly Error NoOpenShift =
        new("cash.no_open_shift", "No hay un turno de caja abierto.", ErrorType.NotFound);

    public static readonly Error ShiftNotFound =
        new("cash.shift_not_found", "El turno de caja no se encontró.", ErrorType.NotFound);

    public static readonly Error ShiftAlreadyClosed =
        new("cash.shift_already_closed", "El turno de caja ya está cerrado.", ErrorType.Conflict);

    public static readonly Error NotShiftOwner =
        new("cash.not_shift_owner", "Solo quien abrió el turno o un administrador puede cerrarlo.", ErrorType.Forbidden);
}
