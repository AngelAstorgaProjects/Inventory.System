-- Path: Inventory.System.Database/functions/R__create_stock_count.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-07T19:14:19Z

CREATE OR REPLACE FUNCTION create_stock_count(
    p_user_id INT
)
RETURNS UUID
LANGUAGE plpgsql
AS $$
DECLARE
    v_stock_count_id UUID;
BEGIN
    -- clock_timestamp() is taken after the product locks, as in create_stock_movement
    INSERT INTO stock_counts (user_id, created_at)
    VALUES (p_user_id, clock_timestamp())
    RETURNING id INTO v_stock_count_id;

    RETURN v_stock_count_id;
END
$$;
