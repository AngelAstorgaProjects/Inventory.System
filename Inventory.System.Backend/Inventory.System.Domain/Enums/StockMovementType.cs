namespace Inventory.System.Domain.Enums;

// Values match ck_stock_movements_movement_type_valid
public enum StockMovementType : short
{
    Entry = 0,
    Adjustment = 1,
    Sale = 2,
    // The adjustment that resolved a difference of a stock count
    Resolution = 3
}
