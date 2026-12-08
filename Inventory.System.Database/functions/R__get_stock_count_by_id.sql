-- Path: Inventory.System.Database/functions/R__get_stock_count_by_id.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-07T19:18:52Z

CREATE OR REPLACE FUNCTION get_stock_count_by_id(
    p_stock_count_id UUID
)
RETURNS TABLE
(
    id UUID,
    user_id INT,
    user_full_name TEXT,
    created_at TIMESTAMP WITH TIME ZONE
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    RETURN QUERY
    SELECT
        c.id,
        c.user_id,
        u.name || ' ' || u.last_name AS user_full_name,
        c.created_at
    FROM stock_counts c
    JOIN users u ON u.id = c.user_id
    WHERE c.id = p_stock_count_id;
END
$$;
