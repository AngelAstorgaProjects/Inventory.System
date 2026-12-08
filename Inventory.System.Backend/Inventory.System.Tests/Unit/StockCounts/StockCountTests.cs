using Inventory.System.Domain.Entities;

namespace Inventory.System.Tests.Unit.StockCounts;

public sealed class StockCountTests
{
    [Fact]
    public void StockCount_WithoutProducts_Throws()
    {
        Assert.Throws<ArgumentException>(() => new StockCount(1, []));
    }

    [Fact]
    public void StockCount_WithMoreProductsThanTheLimit_Throws()
    {
        var items = Enumerable.Range(1, StockCount.MaxItems + 1).Select(id => new StockCountItem(id, 0, 0)).ToList();

        Assert.Throws<ArgumentException>(() => new StockCount(1, items));
    }

    [Fact]
    public void StockCount_WithARepeatedProduct_Throws()
    {
        Assert.Throws<ArgumentException>(() => new StockCount(1, [new StockCountItem(1, 5, 5), new StockCountItem(1, 5, 4)]));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    public void StockCountItem_WithANegativeStock_Throws(int expected, int counted)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new StockCountItem(1, expected, counted));
    }
}
