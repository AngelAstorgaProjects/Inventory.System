-- Path: Inventory.System.Database/functions/R__get_stock_count_items_by_stock_count_id.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-07T19:18:53Z

CREATE OR REPLACE FUNCTION get_stock_count_items_by_stock_count_id(
    p_stock_count_id UUID
)
RETURNS TABLE
(
    id UUID,
    product_id INT,
    product_name VARCHAR(100),
    expected_stock INT,
    counted_stock INT,
    difference INT,
    current_stock INT,
    resolved_at TIMESTAMP WITH TIME ZONE,
    resolved_by_full_name TEXT,
    resolution_reason VARCHAR(500),
    stock_movement_id UUID
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    -- LEFT JOIN: matching and pending items have no resolver
    RETURN QUERY
    SELECT
        ci.id,
        ci.product_id,
        p.name,
        ci.expected_stock,
        ci.counted_stock,
        ci.counted_stock - ci.expected_stock AS difference,
        p.stock_quantity AS current_stock,
        ci.resolved_at,
        u.name || ' ' || u.last_name AS resolved_by_full_name,
        ci.resolution_reason,
        ci.stock_movement_id
    FROM stock_count_items ci
    JOIN products p ON p.id = ci.product_id
    LEFT JOIN users u ON u.id = ci.resolved_by
    WHERE ci.stock_count_id = p_stock_count_id
    ORDER BY p.name, ci.id;
END
$$;
