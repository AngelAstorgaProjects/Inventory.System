namespace Inventory.System.Application.Common.Models.SaleModels;

public record SaleLine(int ProductId, int Quantity);

// ExpectedTotal is the total the screen showed when charging; the sale is refused if prices changed since
public record RegisterSaleCommand(Guid Id, IReadOnlyList<SaleLine> Lines, decimal ExpectedTotal, decimal AmountReceived);
