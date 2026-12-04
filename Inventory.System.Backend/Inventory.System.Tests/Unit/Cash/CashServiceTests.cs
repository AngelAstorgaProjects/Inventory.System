using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Common.Models.CashModels;
using Inventory.System.Application.Services;
using Inventory.System.Domain.Enums;
using Inventory.System.Tests.Unit.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace Inventory.System.Tests.Unit.Cash;

public sealed class CashServiceTests
{
    private const int OwnerId = 4;
    private const int OtherUserId = 9;

    private readonly FakeCashRepository _cash = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly CashService _service;

    public CashServiceTests()
    {
        _service = new CashService(_cash, _unitOfWork, NullLogger<CashService>.Instance);
    }

    private Guid AddShift(decimal openingBalance = 100m, decimal cashSalesTotal = 0m, bool isClosed = false)
    {
        var id = Guid.NewGuid();
        _cash.Shifts[id] = new LockedCashShift(OwnerId, openingBalance, isClosed, cashSalesTotal);
        return id;
    }

    // --- Open ---

    [Fact]
    public async Task Open_WithoutAnOpenShift_LocksTheRegisterThenChecksThenCreates()
    {
        var result = await _service.OpenCashShiftAsync(new OpenCashShiftCommand(0m), OwnerId);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, _unitOfWork.Transactions);
        Assert.Equal(["lock-register", "get-open", "create-shift"], _cash.Calls);
        var shift = Assert.Single(_cash.CreatedShifts);
        Assert.Equal((OwnerId, 0m), (shift.OpenedByUserId, shift.OpeningBalance));
    }

    [Fact]
    public async Task Open_WithAnOpenShift_ReturnsShiftAlreadyOpen_AndCreatesNothing()
    {
        _cash.OpenShift = FakeCashRepository.Detail(Guid.NewGuid());

        var result = await _service.OpenCashShiftAsync(new OpenCashShiftCommand(10m), OwnerId);

        Assert.Equal(CashErrors.ShiftAlreadyOpen, result.Error);
        Assert.Empty(_cash.CreatedShifts);
    }

    [Fact]
    public async Task Open_WithAnInvalidBalance_ThrowsBeforeTouchingTheDatabase()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _service.OpenCashShiftAsync(new OpenCashShiftCommand(-1m), OwnerId));

        Assert.Empty(_cash.Calls);
    }

    // --- Open shift ---

    [Fact]
    public async Task GetOpen_WithoutAnOpenShift_ReturnsNoOpenShift()
    {
        Assert.Equal(CashErrors.NoOpenShift, (await _service.GetOpenCashShiftAsync()).Error);
    }

    // --- Close ---

    [Theory]
    [InlineData(350, 0, CashClosingResult.Balanced)]
    [InlineData(340, -10, CashClosingResult.Shortage)]
    [InlineData(355.5, 5.5, CashClosingResult.Surplus)]
    public async Task Close_ByTheOwner_ComputesExpectedDifferenceAndResult(decimal counted, decimal difference, CashClosingResult expectedResult)
    {
        var id = AddShift(openingBalance: 100m, cashSalesTotal: 250m);

        var result = await _service.CloseCashShiftAsync(new CloseCashShiftCommand(id, counted), OwnerId, isAdministrator: false);

        Assert.True(result.IsSuccess);
        Assert.Equal((350m, counted, difference, expectedResult),
            (result.Value!.ExpectedCash, result.Value.CountedCash, result.Value.Difference, result.Value.Result));
        Assert.Equal(["lock-shift", "create-closing"], _cash.Calls);
        Assert.Equal(OwnerId, Assert.Single(_cash.CreatedClosings).UserId);
    }

    [Fact]
    public async Task Close_WithoutSales_ExpectsTheOpeningBalance()
    {
        var id = AddShift(openingBalance: 80m);

        var result = await _service.CloseCashShiftAsync(new CloseCashShiftCommand(id, 80m), OwnerId, isAdministrator: false);

        Assert.Equal((80m, CashClosingResult.Balanced), (result.Value!.ExpectedCash, result.Value.Result));
    }

    [Fact]
    public async Task Close_ByAnAdministrator_ClosesAShiftOpenedByAnotherUser()
    {
        var id = AddShift();

        var result = await _service.CloseCashShiftAsync(new CloseCashShiftCommand(id, 100m), OtherUserId, isAdministrator: true);

        Assert.True(result.IsSuccess);
        Assert.Equal(OtherUserId, Assert.Single(_cash.CreatedClosings).UserId);
    }

    [Fact]
    public async Task Close_ByAClerkWhoDidNotOpenIt_ReturnsNotShiftOwner_AndSavesNothing()
    {
        var id = AddShift();

        var result = await _service.CloseCashShiftAsync(new CloseCashShiftCommand(id, 100m), OtherUserId, isAdministrator: false);

        Assert.Equal(CashErrors.NotShiftOwner, result.Error);
        Assert.Empty(_cash.CreatedClosings);
    }

    [Fact]
    public async Task Close_AMissingShift_ReturnsShiftNotFound()
    {
        var result = await _service.CloseCashShiftAsync(new CloseCashShiftCommand(Guid.NewGuid(), 1m), OwnerId, isAdministrator: true);

        Assert.Equal(CashErrors.ShiftNotFound, result.Error);
    }

    [Fact]
    public async Task Close_AClosedShift_ReturnsShiftAlreadyClosed_AndSavesNothing()
    {
        var id = AddShift(isClosed: true);

        var result = await _service.CloseCashShiftAsync(new CloseCashShiftCommand(id, 1m), OwnerId, isAdministrator: false);

        Assert.Equal(CashErrors.ShiftAlreadyClosed, result.Error);
        Assert.Equal(["lock-shift"], _cash.Calls);
    }

    [Fact]
    public async Task Close_WhenTheUniqueConstraintRejectsIt_ReturnsShiftAlreadyClosed()
    {
        var id = AddShift();
        _cash.ClosingExists = true;

        var result = await _service.CloseCashShiftAsync(new CloseCashShiftCommand(id, 1m), OwnerId, isAdministrator: false);

        Assert.Equal(CashErrors.ShiftAlreadyClosed, result.Error);
    }

    // --- Detail and cut ---

    [Fact]
    public async Task GetById_WhenMissing_ReturnsShiftNotFound()
    {
        Assert.Equal(CashErrors.ShiftNotFound, (await _service.GetCashShiftByIdAsync(Guid.NewGuid())).Error);
    }

    [Fact]
    public async Task Cut_OfAMissingShift_ReturnsShiftNotFound()
    {
        var result = await _service.GetCashCutAsync(new CashCutFilters(Guid.NewGuid(), null, null), CancellationToken.None);

        Assert.Equal(CashErrors.ShiftNotFound, result.Error);
    }

    [Fact]
    public async Task Cut_TotalIsTheSumOfTheProducts()
    {
        var id = AddShift();
        _cash.CutProducts.AddRange([new CashCutProduct(1, "Agua", 3, 45m), new CashCutProduct(2, "Pan", 2, 12.5m)]);

        var result = await _service.GetCashCutAsync(new CashCutFilters(id, null, null), CancellationToken.None);

        Assert.Equal(57.5m, result.Value!.Total);
    }
}
