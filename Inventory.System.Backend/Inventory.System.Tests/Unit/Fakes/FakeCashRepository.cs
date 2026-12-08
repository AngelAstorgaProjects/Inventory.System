using Inventory.System.Application.Common.Models.CashModels;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Domain.Entities;

namespace Inventory.System.Tests.Unit.Fakes;

// Stands in for the database: tests set the shifts that exist, and the fake answers
// what the cash SQL functions would answer.
public sealed class FakeCashRepository : ICashRepository
{
    public CashShiftDetail? OpenShift { get; set; }
    public Dictionary<Guid, LockedCashShift> Shifts { get; } = [];
    public List<CashCutProduct> CutProducts { get; } = [];
    // Simulates a closing saved by another request: create_cash_closing hits the UNIQUE constraint
    public bool ClosingExists { get; set; }

    // Every call in order, to check the lock comes before the reads and writes
    public List<string> Calls { get; } = [];
    public List<CashShift> CreatedShifts { get; } = [];
    public List<CashClosing> CreatedClosings { get; } = [];

    public static CashShiftDetail Detail(Guid id) =>
        new(id, 1, "Test User", 100m, DateTimeOffset.UtcNow, 0, 0m, null, null, null, 0, 0m);

    public Task LockCashRegisterAsync()
    {
        Calls.Add("lock-register");
        return Task.CompletedTask;
    }

    public Task<CashShiftDetail?> GetOpenCashShiftAsync()
    {
        Calls.Add("get-open");
        return Task.FromResult(OpenShift);
    }

    public Task<Guid> CreateCashShiftAsync(CashShift shift)
    {
        Calls.Add("create-shift");
        CreatedShifts.Add(shift);
        return Task.FromResult(Guid.NewGuid());
    }

    public Task<LockedCashShift?> LockCashShiftAsync(Guid id)
    {
        Calls.Add("lock-shift");
        return Task.FromResult(Shifts.GetValueOrDefault(id));
    }

    public Task<Guid?> CreateCashClosingAsync(CashClosing closing)
    {
        Calls.Add("create-closing");
        if (ClosingExists) return Task.FromResult<Guid?>(null);
        CreatedClosings.Add(closing);
        return Task.FromResult<Guid?>(Guid.NewGuid());
    }

    public Task<CashShiftDetail?> GetCashShiftByIdAsync(Guid id) =>
        Task.FromResult(Shifts.ContainsKey(id) ? Detail(id) : null);

    // Listing has no logic in the service; the integration tests cover it
    public Task<PaginationResult<CashShiftDetail>> GetPaginatedCashShiftsAsync(CashShiftPaginationFilters filters, CancellationToken ct) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<CashCutProduct>> GetCashCutAsync(CashCutFilters filters, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CashCutProduct>>(CutProducts);
}
