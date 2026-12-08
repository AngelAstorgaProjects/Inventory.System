using Inventory.System.Application.Common.Models.CashModels;
using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;

namespace Inventory.System.Tests.Unit.Cash;

public sealed class CashEntitiesTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(150.5)]
    [InlineData(99_999_999.99)]
    public void CashShift_WithAValidOpeningBalance_KeepsIt(decimal openingBalance)
    {
        var shift = new CashShift(4, openingBalance);

        Assert.Equal((4, openingBalance), (shift.OpenedByUserId, shift.OpeningBalance));
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100_000_000)]
    public void CashShift_WithAnOpeningBalanceOutOfRange_Throws(decimal openingBalance)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CashShift(4, openingBalance));
    }

    [Fact]
    public void CashShift_WithMoreThanTwoDecimals_Throws()
    {
        Assert.Throws<ArgumentException>(() => new CashShift(4, 10.001m));
    }

    [Fact]
    public void ExpectedCash_IsTheOpeningBalancePlusTheCashSales()
    {
        Assert.Equal(350.75m, CashShift.ExpectedCash(100m, 250.75m));
    }

    [Theory]
    [InlineData(300, 300, 0, CashClosingResult.Balanced)]
    [InlineData(290.5, 300, -9.5, CashClosingResult.Shortage)]
    [InlineData(300.01, 300, 0.01, CashClosingResult.Surplus)]
    public void CashClosing_DerivesTheDifferenceAndResult(decimal counted, decimal expected, decimal difference, CashClosingResult result)
    {
        var closing = new CashClosing(Guid.NewGuid(), 4, counted, expected);

        Assert.Equal((difference, result), (closing.Difference, closing.Result));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(100_000_000)]
    public void CashClosing_WithCountedCashOutOfRange_Throws(decimal counted)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CashClosing(Guid.NewGuid(), 4, counted, 0m));
    }

    [Fact]
    public void CashClosing_WithMoreThanTwoDecimals_Throws()
    {
        Assert.Throws<ArgumentException>(() => new CashClosing(Guid.NewGuid(), 4, 1.234m, 0m));
    }

    [Fact]
    public void OpenShiftDetail_HasExpectedCash_ButNoDifferenceOrResult()
    {
        var shift = new CashShiftDetail(Guid.NewGuid(), 1, "Ana", 100m, DateTimeOffset.UtcNow, 2, 50m, null, null, null, 0, 0m);

        Assert.Equal(150m, shift.ExpectedCash);
        Assert.Null(shift.Difference);
        Assert.Null(shift.Result);
    }

    [Fact]
    public void ClosedShiftDetail_DerivesDifferenceAndResult()
    {
        var shift = new CashShiftDetail(Guid.NewGuid(), 1, "Ana", 100m, DateTimeOffset.UtcNow, 2, 50m, 140m, "Ana", DateTimeOffset.UtcNow, 0, 0m);

        Assert.Equal((-10m, CashClosingResult.Shortage), (shift.Difference, shift.Result));
    }
}
