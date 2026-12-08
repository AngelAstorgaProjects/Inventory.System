-- Path: Inventory.System.Database/functions/R__get_open_cash_shift.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T18:21:11Z


-- The return type changed (late sales); CREATE OR REPLACE cannot change it
DROP FUNCTION IF EXISTS get_open_cash_shift();

CREATE FUNCTION get_open_cash_shift()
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
    -- A shift is open while it has no closing; lock_cash_register keeps it to one at a time
    RETURN QUERY
    SELECT *
    FROM get_cash_shift_by_id((
        SELECT s.id
        FROM cash_shifts s
        WHERE NOT EXISTS (SELECT 1 FROM cash_closings c WHERE c.cash_shift_id = s.id)
        ORDER BY s.opened_at DESC
        LIMIT 1
    ));
END
$$;
