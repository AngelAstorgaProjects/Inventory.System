-- Path: Inventory.System.Database/functions/R__create_cash_shift.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T18:21:12Z


CREATE OR REPLACE FUNCTION create_cash_shift(
    p_opened_by_user_id INT,
    p_opening_balance NUMERIC(10, 2)
)
RETURNS UUID
LANGUAGE plpgsql
AS $$
DECLARE
    v_cash_shift_id UUID;
BEGIN
    -- clock_timestamp() is taken after the register lock, as in create_stock_movement
    INSERT INTO cash_shifts (opened_by_user_id, opening_balance, opened_at)
    VALUES (p_opened_by_user_id, p_opening_balance, clock_timestamp())
    RETURNING id INTO v_cash_shift_id;

    RETURN v_cash_shift_id;
END
$$;
