-- Path: Inventory.System.Database/functions/R__get_daily_sales.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T09:38:05Z

CREATE OR REPLACE FUNCTION get_daily_sales(
    p_time_zone TEXT,
    p_days INT
)
RETURNS TABLE
(
    sale_day DATE,
    sales_count BIGINT,
    amount NUMERIC(14, 2)
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    -- The last p_days local days, today included, oldest first. A day without sales is returned with zeros.
    RETURN QUERY
    SELECT
        d.local_day,
        COUNT(s.id),
        COALESCE(SUM(s.total_amount), 0)::NUMERIC(14, 2)
    FROM (
        SELECT (NOW() AT TIME ZONE p_time_zone)::DATE - n AS local_day
        FROM generate_series(0, p_days - 1) AS n
    ) d
    LEFT JOIN sales s ON s.created_at >= d.local_day::TIMESTAMP AT TIME ZONE p_time_zone
        AND s.created_at < (d.local_day + 1)::TIMESTAMP AT TIME ZONE p_time_zone
    GROUP BY d.local_day
    ORDER BY d.local_day;
END
$$;
