-- Path: Inventory.System.Database/functions/R__get_product_stock_summary.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T09:38:06Z

CREATE OR REPLACE FUNCTION get_product_stock_summary(
    p_low_stock_max INT
)
RETURNS TABLE
(
    total_count BIGINT,
    active_count BIGINT,
    low_stock_count BIGINT
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    RETURN QUERY
    SELECT
        COUNT(*),
        COUNT(*) FILTER (WHERE p.is_active),
        COUNT(*) FILTER (WHERE p.is_active AND p.stock_quantity <= p_low_stock_max)
    FROM products p;
END
$$;
