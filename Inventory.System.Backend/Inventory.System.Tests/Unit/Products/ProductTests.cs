using Inventory.System.Domain.Entities;

namespace Inventory.System.Tests.Unit.Products;

public sealed class ProductTests
{
    [Fact]
    public void Constructor_WithValidData_TrimsTextAndKeepsPrice()
    {
        var product = new Product("  Coca Cola 600ml ", 18.50m, " 7501055300013 ");

        Assert.Equal("Coca Cola 600ml", product.Name);
        Assert.Equal(18.50m, product.UnitPrice);
        Assert.Equal("7501055300013", product.Barcode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void SetName_WhenBlank_Throws(string name)
    {
        var product = new Product("Agua", 10m, "123");

        Assert.Throws<ArgumentException>(() => product.SetName(name));
        Assert.Equal("Agua", product.Name);
    }

    [Fact]
    public void SetName_WhenTooLong_Throws()
    {
        var product = new Product("Agua", 10m, "123");

        Assert.Throws<ArgumentException>(() => product.SetName(new string('a', Product.NameMaxLength + 1)));
    }

    [Fact]
    public void SetBarcode_WhenTooLong_Throws()
    {
        var product = new Product("Agua", 10m, "123");

        Assert.Throws<ArgumentException>(() => product.SetBarcode(new string('1', Product.BarcodeMaxLength + 1)));
    }

    [Fact]
    public void SetUnitPrice_WhenNegative_Throws()
    {
        var product = new Product("Agua", 10m, "123");

        Assert.Throws<ArgumentOutOfRangeException>(() => product.SetUnitPrice(-0.01m));
    }

    [Fact]
    public void SetUnitPrice_WithMoreThanTwoDecimals_Throws()
    {
        var product = new Product("Agua", 10m, "123");

        Assert.Throws<ArgumentException>(() => product.SetUnitPrice(10.005m));
    }

    [Fact]
    public void SetUnitPrice_AboveColumnLimit_Throws()
    {
        var product = new Product("Agua", 10m, "123");

        Assert.Throws<ArgumentOutOfRangeException>(() => product.SetUnitPrice(Product.UnitPriceMax + 0.01m));
    }

    [Fact]
    public void SetUnitPrice_AtColumnLimit_IsAllowed()
    {
        var product = new Product("Agua", 10m, "123");

        product.SetUnitPrice(Product.UnitPriceMax);

        Assert.Equal(Product.UnitPriceMax, product.UnitPrice);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void SetBarcode_WhenBlank_Throws(string barcode)
    {
        var product = new Product("Agua", 10m, "123");

        Assert.Throws<ArgumentException>(() => product.SetBarcode(barcode));
        Assert.Equal("123", product.Barcode);
    }

    [Fact]
    public void Constructor_WithInvalidData_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Product(5, "", 10m, "123"));
    }

    [Fact]
    public void Constructor_WithId_KeepsTheId()
    {
        var product = new Product(5, "Agua", 10m, "123");

        Assert.Equal(5, product.Id);
    }

    [Fact]
    public void SetUnitPrice_Zero_IsAllowed()
    {
        var product = new Product("Agua", 10m, "123");

        product.SetUnitPrice(0m);

        Assert.Equal(0m, product.UnitPrice);
    }
}
