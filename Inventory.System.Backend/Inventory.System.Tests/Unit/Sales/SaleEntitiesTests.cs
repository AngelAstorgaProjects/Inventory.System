using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;

namespace Inventory.System.Tests.Unit.Sales;

public sealed class SaleEntitiesTests
{
    private static readonly Guid ShiftId = Guid.NewGuid();

    [Fact]
    public void Sale_TotalIsTheSumOfTheItems_AndChangeTheRest()
    {
        var sale = new Sale(Guid.NewGuid(), 1, ShiftId, [new SaleItem(1, 2, 12.5m), new SaleItem(2, 3, 0.1m)], 50m);

        Assert.Equal((25.3m, 50m, 24.7m), (sale.Total, sale.AmountReceived, sale.Change));
        Assert.Equal((1, ShiftId, PaymentMethod.Cash), (sale.UserId, sale.CashShiftId, sale.PaymentMethod));
    }

    [Fact]
    public void Sale_WithExactAmount_HasNoChange()
    {
        Assert.Equal(0m, new Sale(Guid.NewGuid(), 1, ShiftId, [new SaleItem(1, 1, 10m)], 10m).Change);
    }

    [Fact]
    public void Sale_WithoutItems_OrWithTooMany_Throws()
    {
        var tooMany = Enumerable.Range(1, Sale.MaxItems + 1).Select(id => new SaleItem(id, 1, 1m)).ToList();

        Assert.Throws<ArgumentException>(() => new Sale(Guid.NewGuid(), 1, ShiftId, [], 0m));
        Assert.Throws<ArgumentException>(() => new Sale(Guid.NewGuid(), 1, ShiftId, tooMany, 1000m));
    }

    [Fact]
    public void Sale_WithARepeatedProduct_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Sale(Guid.NewGuid(), 1, ShiftId, [new SaleItem(1, 1, 1m), new SaleItem(1, 2, 1m)], 10m));
    }

    [Fact]
    public void Sale_WithAnAmountBelowTheTotal_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Sale(Guid.NewGuid(), 1, ShiftId, [new SaleItem(1, 1, 10m)], 9.99m));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(100_000_000)]
    public void Sale_WithAnAmountOutOfRange_Throws(decimal amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Sale(Guid.NewGuid(), 1, ShiftId, [new SaleItem(1, 1, 0m)], amount));
    }

    [Fact]
    public void Sale_WithATotalAboveTheLimit_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Sale(Guid.NewGuid(), 1, ShiftId, [new SaleItem(1, 2, Sale.AmountMax)], Sale.AmountMax));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(StockMovement.QuantityMax + 1)]
    public void SaleItem_WithQuantityOutOfRange_Throws(int quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SaleItem(1, quantity, 1m));
    }

    [Fact]
    public void SaleItem_WithAPriceOfThreeDecimals_Throws()
    {
        Assert.Throws<ArgumentException>(() => new SaleItem(1, 1, 1.005m));
    }

    [Fact]
    public void StockMovementSale_TakesTheQuantityOut_AndKeepsTheSale()
    {
        var saleId = Guid.NewGuid();

        var movement = StockMovement.Sale(3, 1, saleId, 10, 4);

        Assert.Equal((StockMovementType.Sale, 10, 6, saleId), (movement.Type, movement.PreviousStock, movement.NewStock, movement.SaleId));
        Assert.Null(movement.Reason);
    }

    [Fact]
    public void EntryAndAdjustment_HaveNoSale()
    {
        Assert.Null(StockMovement.Entry(3, 1, 0, 1, null).SaleId);
        Assert.Null(StockMovement.Adjustment(3, 1, 4, 2, "Merma").SaleId);
    }

    [Fact]
    public void Sale_WithoutAnId_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Sale(Guid.Empty, 1, ShiftId, [new SaleItem(1, 1, 10m)], 10m));
    }

    // Shift from 08:00 to 16:00; hours of the same day
    [Theory]
    [InlineData(10, 16, 10, false)]
    [InlineData(8, 16, 8, false)]
    [InlineData(16, 16, 16, false)]
    [InlineData(7, 16, 8, true)]
    [InlineData(17, 16, 16, true)]
    // Still open, and now is 20:00
    [InlineData(17, null, 17, false)]
    [InlineData(21, null, 20, true)]
    public void FitToShift_MovesAnImpossibleTimeToTheClosestLimit(int soldAt, int? closedAt, int expected, bool adjusted)
    {
        static DateTimeOffset At(int hour) => new(2026, 12, 8, hour, 0, 0, TimeSpan.Zero);

        Assert.Equal((At(expected), adjusted),
            OfflineSaleInfo.FitToShift(At(soldAt), At(8), closedAt is { } hour ? At(hour) : null, At(20)));
    }
}
