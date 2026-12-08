-- Path: Inventory.System.Database/functions/R__get_paginated_stock_counts.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-07T21:26:39Z

CREATE OR REPLACE FUNCTION get_paginated_stock_counts(
    p_page INT,
    p_page_size INT,
    p_search TEXT,
    p_has_pending BOOLEAN,
    p_from TIMESTAMPTZ,
    p_to TIMESTAMPTZ
)
RETURNS TABLE
(
    id UUID,
    user_full_name TEXT,
    created_at TIMESTAMP WITH TIME ZONE,
    products_count BIGINT,
    differences_count BIGINT,
    pending_count BIGINT,
    total_count BIGINT
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    -- p_search keeps the counts that include a matching product. p_from is inclusive and p_to exclusive,
    -- as in get_paginated_stock_movements
    RETURN QUERY
    SELECT
        c.id,
        u.name || ' ' || u.last_name AS user_full_name,
        c.created_at,
        t.products_count,
        t.differences_count,
        t.pending_count,
        COUNT(*) OVER() AS total_count
    FROM stock_counts c
    JOIN users u ON u.id = c.user_id
    CROSS JOIN LATERAL (
        SELECT
            COUNT(*) AS products_count,
            COUNT(*) FILTER (WHERE ci.counted_stock <> ci.expected_stock) AS differences_count,
            COUNT(*) FILTER (WHERE ci.counted_stock <> ci.expected_stock AND ci.resolved_at IS NULL) AS pending_count
        FROM stock_count_items ci
        WHERE ci.stock_count_id = c.id
    ) t
    WHERE (p_search IS NULL OR EXISTS (
            SELECT 1
            FROM stock_count_items ci
            JOIN products p ON p.id = ci.product_id
            WHERE ci.stock_count_id = c.id
                AND (p.name ILIKE '%' || p_search || '%' OR p.barcode ILIKE '%' || p_search || '%')))
        AND (p_has_pending IS NULL OR (t.pending_count > 0) = p_has_pending)
        AND (p_from IS NULL OR c.created_at >= p_from)
        AND (p_to IS NULL OR c.created_at < p_to)
    ORDER BY c.created_at DESC, c.id DESC
    LIMIT p_page_size OFFSET (p_page - 1) * p_page_size;
END
$$;
