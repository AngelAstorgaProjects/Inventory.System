-- Path: Inventory.System.Database/functions/R__create_sale.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T19:05:57Z

-- The sale id now comes from the client (p_id); without the drop the old signature would stay as an overload
DROP FUNCTION IF EXISTS create_sale(INT, UUID, SMALLINT, NUMERIC, NUMERIC, NUMERIC);

CREATE OR REPLACE FUNCTION create_sale(
    p_id UUID,
    p_user_id INT,
    p_cash_shift_id UUID,
    p_payment_method SMALLINT,
    p_total_amount NUMERIC(10, 2),
    p_amount_received NUMERIC(10, 2),
    p_change_given NUMERIC(10, 2)
)
RETURNS TABLE
(
    id UUID,
    sale_number VARCHAR(50)
)
LANGUAGE plpgsql
AS $$
BEGIN
    -- clock_timestamp() is taken after the shift and product locks, as in create_stock_movement
    RETURN QUERY
    INSERT INTO sales AS s (id, user_id, sale_number, payment_method, total_amount, amount_received, change_given, created_at, cash_shift_id)
    VALUES (p_id, p_user_id, 'V-' || LPAD(nextval('sale_number_seq')::TEXT, 8, '0'), p_payment_method,
        p_total_amount, p_amount_received, p_change_given, clock_timestamp(), p_cash_shift_id)
    RETURNING s.id, s.sale_number;
END
$$;
