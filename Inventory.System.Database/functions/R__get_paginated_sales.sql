-- Path: Inventory.System.Database/functions/R__get_paginated_sales.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T19:05:59Z

CREATE OR REPLACE FUNCTION get_paginated_sales(
    p_page INT,
    p_page_size INT,
    p_search TEXT,
    p_user_id INT,
    p_from TIMESTAMPTZ,
    p_to TIMESTAMPTZ,
    p_order_by TEXT,
    p_order_direction TEXT
)
RETURNS TABLE
(
    id UUID,
    sale_number VARCHAR(50),
    user_id INT,
    user_full_name TEXT,
    item_count BIGINT,
    total_amount NUMERIC(10, 2),
    created_at TIMESTAMP WITH TIME ZONE,
    total_count BIGINT
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    -- p_from is inclusive and p_to exclusive on the sale date, as in get_paginated_stock_movements
    RETURN QUERY
    SELECT
        s.id,
        s.sale_number,
        s.user_id,
        u.name || ' ' || u.last_name AS user_full_name,
        (SELECT COALESCE(SUM(si.quantity), 0) FROM sale_items si WHERE si.sale_id = s.id)::BIGINT AS item_count,
        s.total_amount,
        s.created_at,
        COUNT(*) OVER() AS total_count
    FROM sales s
    JOIN users u ON u.id = s.user_id
    WHERE (p_search IS NULL OR s.sale_number ILIKE '%' || p_search || '%')
        AND (p_user_id IS NULL OR s.user_id = p_user_id)
        AND (p_from IS NULL OR s.created_at >= p_from)
        AND (p_to IS NULL OR s.created_at < p_to)
    ORDER BY
        CASE WHEN LOWER(p_order_by) = 'createdat' AND LOWER(p_order_direction) = 'ascending' THEN s.created_at END ASC,
        CASE WHEN LOWER(p_order_by) = 'createdat' AND LOWER(p_order_direction) = 'descending' THEN s.created_at END DESC,
        CASE WHEN LOWER(p_order_by) = 'total' AND LOWER(p_order_direction) = 'ascending' THEN s.total_amount END ASC,
        CASE WHEN LOWER(p_order_by) = 'total' AND LOWER(p_order_direction) = 'descending' THEN s.total_amount END DESC,
        s.created_at DESC,
        s.id DESC
    LIMIT p_page_size OFFSET (p_page - 1) * p_page_size;
END
$$;
