namespace Inventory.System.Application.Common.Models.SaleModels;

// What the screen needs right after charging: the number and the change to hand over
public record RegisteredSale(Guid Id, string SaleNumber, decimal Total, decimal AmountReceived, decimal Change);
