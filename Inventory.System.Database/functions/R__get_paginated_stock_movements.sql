-- Path: Inventory.System.Database/functions/R__get_paginated_stock_movements.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T16:51:00Z

-- The version without p_product_id would make calls with eight arguments ambiguous
DROP FUNCTION IF EXISTS get_paginated_stock_movements(INT, INT, TEXT, SMALLINT, TIMESTAMPTZ, TIMESTAMPTZ, TEXT, TEXT);

-- The return type changed (stock_count_id); CREATE OR REPLACE cannot change it
DROP FUNCTION IF EXISTS get_paginated_stock_movements(INT, INT, TEXT, SMALLINT, TIMESTAMPTZ, TIMESTAMPTZ, TEXT, TEXT, INT);

CREATE FUNCTION get_paginated_stock_movements(
    p_page INT,
    p_page_size INT,
    p_search TEXT,
    p_movement_type SMALLINT,
    p_from TIMESTAMPTZ,
    p_to TIMESTAMPTZ,
    p_order_by TEXT,
    p_order_direction TEXT,
    p_product_id INT DEFAULT NULL
)
RETURNS TABLE
(
    id UUID,
    product_id INT,
    product_name VARCHAR(100),
    movement_type SMALLINT,
    quantity INT,
    previous_stock INT,
    new_stock INT,
    reason VARCHAR(500),
    user_full_name TEXT,
    created_at TIMESTAMP WITH TIME ZONE,
    stock_count_id UUID,
    total_count BIGINT
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    -- p_from is inclusive and p_to exclusive, so consecutive ranges never share a movement.
    -- LEFT JOIN: only the adjustments that resolved a difference have a count, and at most one (stock_movement_id is unique).
    RETURN QUERY
    SELECT
        m.id,
        m.product_id,
        p.name,
        m.movement_type,
        m.new_stock - m.previous_stock AS quantity,
        m.previous_stock,
        m.new_stock,
        m.reason,
        u.name || ' ' || u.last_name AS user_full_name,
        m.created_at,
        ci.stock_count_id,
        COUNT(*) OVER() AS total_count
    FROM stock_movements m
    JOIN products p ON p.id = m.product_id
    JOIN users u ON u.id = m.user_id
    LEFT JOIN stock_count_items ci ON ci.stock_movement_id = m.id
    WHERE (p_search IS NULL OR p.name ILIKE '%' || p_search || '%'
        OR p.barcode ILIKE '%' || p_search || '%')
        AND (p_product_id IS NULL OR m.product_id = p_product_id)
        AND (p_movement_type IS NULL OR m.movement_type = p_movement_type)
        AND (p_from IS NULL OR m.created_at >= p_from)
        AND (p_to IS NULL OR m.created_at < p_to)
    ORDER BY
        CASE WHEN LOWER(p_order_by) = 'createdat' AND LOWER(p_order_direction) = 'ascending' THEN m.created_at END ASC,
        CASE WHEN LOWER(p_order_by) = 'createdat' AND LOWER(p_order_direction) = 'descending' THEN m.created_at END DESC,
        CASE WHEN LOWER(p_order_by) = 'productname' AND LOWER(p_order_direction) = 'ascending' THEN p.name END ASC,
        CASE WHEN LOWER(p_order_by) = 'productname' AND LOWER(p_order_direction) = 'descending' THEN p.name END DESC,
        m.created_at DESC,
        m.id DESC
    LIMIT p_page_size OFFSET (p_page - 1) * p_page_size;
END
$$;
