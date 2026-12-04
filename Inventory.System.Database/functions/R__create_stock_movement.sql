-- Path: Inventory.System.Database/functions/R__create_stock_movement.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T16:51:00Z

CREATE OR REPLACE FUNCTION create_stock_movement(
    p_product_id INT,
    p_user_id INT,
    p_sale_id UUID,
    p_movement_type SMALLINT,
    p_previous_stock INT,
    p_new_stock INT,
    p_reason VARCHAR(500)
)
RETURNS UUID
LANGUAGE plpgsql
AS $$
DECLARE
    v_stock_movement_id UUID;
BEGIN
    -- clock_timestamp() is taken after the row lock; the default (transaction start) could date a movement
    -- that waited for the lock before the one that held it, and the history would show them out of order
    INSERT INTO stock_movements (product_id, user_id, sale_id, movement_type, previous_stock, new_stock, reason, created_at)
    VALUES (p_product_id, p_user_id, p_sale_id, p_movement_type, p_previous_stock, p_new_stock, p_reason, clock_timestamp())
    RETURNING id INTO v_stock_movement_id;

    RETURN v_stock_movement_id;
END
$$;
