namespace Inventory.System.Application.Common.Models.CashModels;

public record CashCutProduct(int ProductId, string ProductName, long Quantity, decimal Amount);

public record CashCut(IReadOnlyList<CashCutProduct> Products)
{
    public decimal Total => Products.Sum(product => product.Amount);
}
