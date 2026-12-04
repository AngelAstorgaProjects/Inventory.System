using Inventory.System.Application.Common.Models.CashModels;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Domain.Entities;

namespace Inventory.System.Application.Interfaces.Persistence;

public interface ICashRepository
{
    // Call inside IUnitOfWork.ExecuteInTransactionAsync: the lock lasts until it ends
    Task LockCashRegisterAsync();

    Task<CashShiftDetail?> GetOpenCashShiftAsync();

    Task<Guid> CreateCashShiftAsync(CashShift shift);

    // Call inside IUnitOfWork.ExecuteInTransactionAsync: the row stays locked until it ends. Null when it does not exist.
    Task<LockedCashShift?> LockCashShiftAsync(Guid id);

    // Null when the shift already has a closing (UNIQUE cash_shift_id)
    Task<Guid?> CreateCashClosingAsync(CashClosing closing);

    Task<CashShiftDetail?> GetCashShiftByIdAsync(Guid id);

    Task<PaginationResult<CashShiftDetail>> GetPaginatedCashShiftsAsync(CashShiftPaginationFilters filters, CancellationToken ct);

    Task<IReadOnlyList<CashCutProduct>> GetCashCutAsync(CashCutFilters filters, CancellationToken ct);
}
