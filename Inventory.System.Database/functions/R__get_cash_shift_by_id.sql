-- Path: Inventory.System.Database/functions/R__get_cash_shift_by_id.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T18:21:13Z


-- The return type changed (late sales); CREATE OR REPLACE cannot change it
DROP FUNCTION IF EXISTS get_cash_shift_by_id(UUID);

CREATE FUNCTION get_cash_shift_by_id(
    p_cash_shift_id UUID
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
    late_sales_total NUMERIC(12, 2)
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    -- Expected cash, difference and result are derived in the API from these columns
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
        t.late_sales_total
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
    WHERE s.id = p_cash_shift_id;
END
$$;
