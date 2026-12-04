using Inventory.System.Application.Common.Models.CashModels;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Interfaces.Services;

public interface ICashService
{
    Task<Result<Guid>> OpenCashShiftAsync(OpenCashShiftCommand command, int currentUserId);

    Task<Result<CashShiftDetail>> GetOpenCashShiftAsync();

    // A clerk closes only the shift they opened; an administrator closes any
    Task<Result<CashClosingSummary>> CloseCashShiftAsync(CloseCashShiftCommand command, int currentUserId, bool isAdministrator);

    Task<Result<CashShiftDetail>> GetCashShiftByIdAsync(Guid id);

    Task<PaginationResult<CashShiftDetail>> GetPaginatedCashShiftsAsync(CashShiftPaginationFilters filters, CancellationToken ct);

    Task<Result<CashCut>> GetCashCutAsync(CashCutFilters filters, CancellationToken ct);
}
