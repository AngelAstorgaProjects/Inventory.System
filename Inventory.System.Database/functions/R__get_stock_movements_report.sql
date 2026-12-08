-- Path: Inventory.System.Database/functions/R__get_stock_movements_report.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T00:49:23Z


CREATE OR REPLACE FUNCTION get_stock_movements_report(
    p_search TEXT,
    p_movement_type SMALLINT,
    p_from TIMESTAMPTZ,
    p_to TIMESTAMPTZ,
    p_limit INT
)
RETURNS TABLE
(
    created_at TIMESTAMP WITH TIME ZONE,
    product_name VARCHAR(100),
    barcode VARCHAR(50),
    movement_type SMALLINT,
    quantity INT,
    previous_stock INT,
    new_stock INT,
    reason VARCHAR(500),
    user_full_name TEXT,
    sale_number VARCHAR(50),
    unit_price NUMERIC(10, 2)
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    -- p_from is inclusive and p_to exclusive, and the search is the one of get_paginated_stock_movements.
    -- LEFT JOIN: only sale movements have a sale. A sale has one item per product, so the join repeats no movement.
    RETURN QUERY
    SELECT
        m.created_at,
        p.name,
        p.barcode,
        m.movement_type,
        m.new_stock - m.previous_stock,
        m.previous_stock,
        m.new_stock,
        m.reason,
        u.name || ' ' || u.last_name,
        s.sale_number,
        si.price
    FROM stock_movements m
    JOIN products p ON p.id = m.product_id
    JOIN users u ON u.id = m.user_id
    LEFT JOIN sales s ON s.id = m.sale_id
    LEFT JOIN sale_items si ON si.sale_id = m.sale_id AND si.product_id = m.product_id
    WHERE (p_search IS NULL OR p.name ILIKE '%' || p_search || '%'
        OR p.barcode ILIKE '%' || p_search || '%')
        AND (p_movement_type IS NULL OR m.movement_type = p_movement_type)
        AND m.created_at >= p_from
        AND m.created_at < p_to
    ORDER BY m.created_at DESC, m.id DESC
    LIMIT p_limit;
END
$$;
