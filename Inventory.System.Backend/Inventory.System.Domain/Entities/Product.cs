namespace Inventory.System.Domain.Entities;

public class Product
{
    public const int NameMaxLength = 100;
    public const int BarcodeMaxLength = 50;
    public const decimal UnitPriceMax = 99_999_999.99m;
    public int Id { get; }
    public string Name { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public string Barcode { get; private set; } = string.Empty;

    public Product(string name, decimal unitPrice, string barcode) : this(0, name, unitPrice, barcode)
    {
    }

    public Product(int id, string name, decimal unitPrice, string barcode)
    {
        Id = id;
        SetName(name);
        SetUnitPrice(unitPrice);
        SetBarcode(barcode);
    }

    public void SetName(string name)
    {
        Name = RequiredText(name, NameMaxLength, nameof(name));
    }

    public void SetUnitPrice(decimal unitPrice)
    {
        if (unitPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Unit price cannot be negative.");

        if (unitPrice > UnitPriceMax)
            throw new ArgumentOutOfRangeException(nameof(unitPrice), $"Unit price cannot exceed {UnitPriceMax}.");

        if (decimal.Round(unitPrice, 2) != unitPrice)
            throw new ArgumentException("Unit price cannot have more than two decimals.", nameof(unitPrice));

        UnitPrice = unitPrice;
    }

    public void SetBarcode(string barcode)
    {
        Barcode = RequiredText(barcode, BarcodeMaxLength, nameof(barcode));
    }

    private static string RequiredText(string value, int maxLength, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Value is required.", paramName);

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new ArgumentException($"Value cannot exceed {maxLength} characters.", paramName);

        return trimmed;
    }
}
