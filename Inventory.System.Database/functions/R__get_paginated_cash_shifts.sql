-- Path: Inventory.System.Database/functions/R__get_paginated_cash_shifts.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T18:21:14Z


-- The return type changed (late sales); CREATE OR REPLACE cannot change it
DROP FUNCTION IF EXISTS get_paginated_cash_shifts(INT, INT, BOOLEAN, TIMESTAMPTZ, TIMESTAMPTZ, TEXT, TEXT);

CREATE FUNCTION get_paginated_cash_shifts(
    p_page INT,
    p_page_size INT,
    p_is_closed BOOLEAN,
    p_from TIMESTAMPTZ,
    p_to TIMESTAMPTZ,
    p_order_by TEXT,
    p_order_direction TEXT
)
RETURNS TABLE
(
    id UUID,
    opened_by_user_id INT,
    opened_by_full_name TEXT,
    opening_balance NUMERIC(10, 2),
    opened_at TIMESTAMP WITH TIME ZONE,
    sales_count BIGINT,
    cash_sales_total NUMERIC(12, 2),
    counted_cash NUMERIC(10, 2),
    closed_by_full_name TEXT,
    closed_at TIMESTAMP WITH TIME ZONE,
    late_sales_count BIGINT,
    late_sales_total NUMERIC(12, 2),
    total_count BIGINT
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    -- p_from is inclusive and p_to exclusive on the opening date, as in get_paginated_stock_movements
    RETURN QUERY
    SELECT
        s.id,
        s.opened_by_user_id,
        ou.name || ' ' || ou.last_name,
        s.opening_balance,
        s.opened_at,
        t.sales_count,
        t.cash_sales_total,
        c.counted_cash,
        cu.name || ' ' || cu.last_name,
        c.closed_at,
        t.late_sales_count,
        t.late_sales_total,
        COUNT(*) OVER() AS total_count
    FROM cash_shifts s
    JOIN users ou ON ou.id = s.opened_by_user_id
    LEFT JOIN cash_closings c ON c.cash_shift_id = s.id
    LEFT JOIN users cu ON cu.id = c.user_id
    CROSS JOIN LATERAL (
        -- Late sales were made offline and arrived after the closing. They count in the totals too: their cash was in the drawer
        SELECT
            COUNT(*) AS sales_count,
            COALESCE(SUM(sa.total_amount), 0)::NUMERIC(12, 2) AS cash_sales_total,
            COUNT(*) FILTER (WHERE sa.synced_at > c.closed_at) AS late_sales_count,
            COALESCE(SUM(sa.total_amount) FILTER (WHERE sa.synced_at > c.closed_at), 0)::NUMERIC(12, 2) AS late_sales_total
        FROM sales sa
        WHERE sa.cash_shift_id = s.id AND sa.payment_method = 0
    ) t
    WHERE (p_is_closed IS NULL OR (c.id IS NOT NULL) = p_is_closed)
        AND (p_from IS NULL OR s.opened_at >= p_from)
        AND (p_to IS NULL OR s.opened_at < p_to)
    ORDER BY
        CASE WHEN LOWER(p_order_by) = 'openedat' AND LOWER(p_order_direction) = 'ascending' THEN s.opened_at END ASC,
        CASE WHEN LOWER(p_order_by) = 'openedat' AND LOWER(p_order_direction) = 'descending' THEN s.opened_at END DESC,
        s.opened_at DESC,
        s.id DESC
    LIMIT p_page_size OFFSET (p_page - 1) * p_page_size;
END
$$;
