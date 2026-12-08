-- Path: Inventory.System.Database/functions/R__resolve_stock_count_item.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-07T19:33:12Z

CREATE OR REPLACE FUNCTION resolve_stock_count_item(
    p_stock_count_item_id UUID,
    p_resolved_by INT,
    p_resolution_reason VARCHAR(500),
    p_stock_movement_id UUID
)
RETURNS BOOLEAN
LANGUAGE plpgsql
AS $$
BEGIN
    -- p_stock_movement_id is the adjustment that fixed the stock, or NULL when the stock was right and the count wrong.
    -- FALSE means nothing was resolved: the item is missing, matches, is already resolved, or the movement is not a
    -- resolution (3) of its product. The caller must then roll back the adjustment saved in the same transaction.
    UPDATE stock_count_items ci
    SET resolved_at = clock_timestamp(),
        resolved_by = p_resolved_by,
        resolution_reason = p_resolution_reason,
        stock_movement_id = p_stock_movement_id
    WHERE ci.id = p_stock_count_item_id
        AND ci.resolved_at IS NULL
        AND ci.counted_stock <> ci.expected_stock
        AND (p_stock_movement_id IS NULL OR EXISTS (
            SELECT 1
            FROM stock_movements m
            WHERE m.id = p_stock_movement_id
                AND m.product_id = ci.product_id
                AND m.movement_type = 3));

    RETURN FOUND;
END
$$;
