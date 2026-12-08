using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;

namespace Inventory.System.Tests.Unit.Inventory;

public sealed class StockMovementTests
{
    [Fact]
    public void Entry_AddsTheQuantityToThePreviousStock()
    {
        var movement = StockMovement.Entry(3, 1, 10, 5, " Compra al proveedor ");

        Assert.Equal((3, 1, StockMovementType.Entry), (movement.ProductId, movement.UserId, movement.Type));
        Assert.Equal((10, 15), (movement.PreviousStock, movement.NewStock));
        Assert.Equal("Compra al proveedor", movement.Reason);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Entry_WithoutReason_StoresNull(string? reason)
    {
        Assert.Null(StockMovement.Entry(3, 1, 0, 1, reason).Reason);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(StockMovement.QuantityMax + 1)]
    public void Entry_WithQuantityOutOfRange_Throws(int quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => StockMovement.Entry(3, 1, 0, quantity, null));
    }

    [Fact]
    public void Entry_AtQuantityLimit_IsAllowed()
    {
        Assert.Equal(StockMovement.QuantityMax, StockMovement.Entry(3, 1, 0, StockMovement.QuantityMax, null).NewStock);
    }

    [Fact]
    public void Entry_ThatWouldOverflowTheStock_Throws()
    {
        Assert.Throws<OverflowException>(() => StockMovement.Entry(3, 1, int.MaxValue, 1, null));
    }

    [Fact]
    public void Adjustment_SetsTheActualStock_InBothDirections()
    {
        var down = StockMovement.Adjustment(3, 1, 10, 7, "Merma");
        var up = StockMovement.Adjustment(3, 1, 7, 9, "Conteo");

        Assert.Equal((StockMovementType.Adjustment, 10, 7, "Merma"), (down.Type, down.PreviousStock, down.NewStock, down.Reason));
        Assert.Equal(9, up.NewStock);
    }

    [Fact]
    public void Adjustment_ToZero_IsAllowed()
    {
        Assert.Equal(0, StockMovement.Adjustment(3, 1, 4, 0, "Caducado").NewStock);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Adjustment_WithoutReason_Throws(string reason)
    {
        Assert.Throws<ArgumentException>(() => StockMovement.Adjustment(3, 1, 4, 2, reason));
    }

    [Fact]
    public void Adjustment_ToNegativeStock_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => StockMovement.Adjustment(3, 1, 4, -1, "Merma"));
    }

    [Fact]
    public void Adjustment_WithoutChange_Throws()
    {
        Assert.Throws<ArgumentException>(() => StockMovement.Adjustment(3, 1, 4, 4, "Conteo"));
    }

    [Fact]
    public void Movement_WithReasonTooLong_Throws()
    {
        var reason = new string('a', StockMovement.ReasonMaxLength + 1);

        Assert.Throws<ArgumentException>(() => StockMovement.Entry(3, 1, 0, 1, reason));
        Assert.Throws<ArgumentException>(() => StockMovement.Adjustment(3, 1, 4, 2, reason));
    }

    // An offline sale can take more than the stock; an entry or an adjustment fixes it later (RN-003)
    [Fact]
    public void Sale_OfMoreThanTheStock_LeavesItNegative()
    {
        Assert.Equal(-2, StockMovement.Sale(3, 1, Guid.NewGuid(), 1, 3).NewStock);
    }

    [Theory]
    [InlineData(10, 8)]
    [InlineData(1, -1)]
    public void Entry_OnNegativeStock_AddsToIt(int quantity, int newStock)
    {
        Assert.Equal(newStock, StockMovement.Entry(3, 1, -2, quantity, null).NewStock);
    }

    [Fact]
    public void Adjustment_OfNegativeStock_SetsTheActualStock()
    {
        Assert.Equal(5, StockMovement.Adjustment(3, 1, -2, 5, "Conteo").NewStock);
        Assert.Throws<ArgumentOutOfRangeException>(() => StockMovement.Adjustment(3, 1, -2, -1, "Conteo"));
    }
}
