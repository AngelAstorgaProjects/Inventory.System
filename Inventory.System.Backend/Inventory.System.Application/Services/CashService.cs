using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Common.Models.CashModels;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Results;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Inventory.System.Application.Services;

public class CashService : ICashService
{
    private readonly ICashRepository _cashRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CashService> _logger;

    public CashService(ICashRepository cashRepository, IUnitOfWork unitOfWork, ILogger<CashService> logger)
    {
        _cashRepository = cashRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<Guid>> OpenCashShiftAsync(OpenCashShiftCommand command, int currentUserId)
    {
        var shift = new CashShift(currentUserId, command.OpeningBalance);

        Result<Guid> result = null!;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // The register lock makes the check and the insert one step for concurrent openings
            await _cashRepository.LockCashRegisterAsync();

            var open = await _cashRepository.GetOpenCashShiftAsync();
            if (open is not null)
            {
                _logger.LogWarning("Cash shift not opened by user {UserId}: shift {CashShiftId} is still open", currentUserId, open.Id);
                result = Result<Guid>.Failure(CashErrors.ShiftAlreadyOpen);
                return;
            }

            result = Result<Guid>.Success(await _cashRepository.CreateCashShiftAsync(shift));
        });

        if (result.IsSuccess)
        {
            _logger.LogInformation("Cash shift {CashShiftId} opened by user {UserId}", result.Value, currentUserId);
        }

        return result;
    }

    public async Task<Result<CashShiftDetail>> GetOpenCashShiftAsync()
    {
        var shift = await _cashRepository.GetOpenCashShiftAsync();
        return shift is null
            ? Result<CashShiftDetail>.Failure(CashErrors.NoOpenShift)
            : Result<CashShiftDetail>.Success(shift);
    }

    public async Task<Result<CashClosingSummary>> CloseCashShiftAsync(CloseCashShiftCommand command, int currentUserId, bool isAdministrator)
    {
        Result<CashClosingSummary> result = null!;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // Locking the shift keeps sales out of it until the closing is saved, so the expected cash counts them all
            var shift = await _cashRepository.LockCashShiftAsync(command.CashShiftId);
            if (shift is null)
            {
                _logger.LogWarning("Cash shift {CashShiftId} not found for closing", command.CashShiftId);
                result = Result<CashClosingSummary>.Failure(CashErrors.ShiftNotFound);
                return;
            }

            if (!isAdministrator && shift.OpenedByUserId != currentUserId)
            {
                _logger.LogWarning("User {UserId} cannot close cash shift {CashShiftId} opened by another user", currentUserId, command.CashShiftId);
                result = Result<CashClosingSummary>.Failure(CashErrors.NotShiftOwner);
                return;
            }

            if (shift.IsClosed)
            {
                _logger.LogWarning("Cash shift {CashShiftId} is already closed", command.CashShiftId);
                result = Result<CashClosingSummary>.Failure(CashErrors.ShiftAlreadyClosed);
                return;
            }

            var closing = new CashClosing(command.CashShiftId, currentUserId, command.CountedCash,
                CashShift.ExpectedCash(shift.OpeningBalance, shift.CashSalesTotal));

            var closingId = await _cashRepository.CreateCashClosingAsync(closing);
            result = closingId is { } id
                ? Result<CashClosingSummary>.Success(new CashClosingSummary(id, closing.CashShiftId, closing.ExpectedCash,
                    closing.CountedCash, closing.Difference, closing.Result))
                : Result<CashClosingSummary>.Failure(CashErrors.ShiftAlreadyClosed);
        });

        if (result.IsSuccess)
        {
            _logger.LogInformation("Cash shift {CashShiftId} closed by user {UserId} with result {Result}",
                command.CashShiftId, currentUserId, result.Value!.Result);
        }

        return result;
    }

    public async Task<Result<CashShiftDetail>> GetCashShiftByIdAsync(Guid id)
    {
        var shift = await _cashRepository.GetCashShiftByIdAsync(id);

        if (shift is null)
        {
            _logger.LogWarning("Cash shift {CashShiftId} not found", id);
            return Result<CashShiftDetail>.Failure(CashErrors.ShiftNotFound);
        }

        return Result<CashShiftDetail>.Success(shift);
    }

    public Task<PaginationResult<CashShiftDetail>> GetPaginatedCashShiftsAsync(CashShiftPaginationFilters filters, CancellationToken ct) =>
        _cashRepository.GetPaginatedCashShiftsAsync(filters, ct);

    public async Task<Result<CashCut>> GetCashCutAsync(CashCutFilters filters, CancellationToken ct)
    {
        // A missing shift is reported; a shift or period without sales is an empty cut
        if (filters.CashShiftId is { } shiftId && await _cashRepository.GetCashShiftByIdAsync(shiftId) is null)
        {
            _logger.LogWarning("Cash shift {CashShiftId} not found for a cash cut", shiftId);
            return Result<CashCut>.Failure(CashErrors.ShiftNotFound);
        }

        return Result<CashCut>.Success(new CashCut(await _cashRepository.GetCashCutAsync(filters, ct)));
    }
}
