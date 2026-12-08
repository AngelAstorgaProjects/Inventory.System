-- Path: Inventory.System.Database/functions/R__get_stock_movement_by_id.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T16:51:01Z

-- A previous version also returned stock_count_id; CREATE OR REPLACE cannot change the return type
DROP FUNCTION IF EXISTS get_stock_movement_by_id(UUID);

CREATE FUNCTION get_stock_movement_by_id(
    p_stock_movement_id UUID
)
RETURNS TABLE
(
    id UUID,
    product_id INT,
    product_name VARCHAR(100),
    sale_id UUID,
    movement_type SMALLINT,
    quantity INT,
    previous_stock INT,
    new_stock INT,
    reason VARCHAR(500),
    user_full_name TEXT,
    created_at TIMESTAMP WITH TIME ZONE
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    RETURN QUERY
    SELECT
        m.id,
        m.product_id,
        p.name,
        m.sale_id,
        m.movement_type,
        m.new_stock - m.previous_stock AS quantity,
        m.previous_stock,
        m.new_stock,
        m.reason,
        u.name || ' ' || u.last_name AS user_full_name,
        m.created_at
    FROM stock_movements m
    JOIN products p ON p.id = m.product_id
    JOIN users u ON u.id = m.user_id
    WHERE m.id = p_stock_movement_id;
END
$$;
