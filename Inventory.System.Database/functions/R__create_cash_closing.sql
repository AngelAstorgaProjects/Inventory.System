-- Path: Inventory.System.Database/functions/R__create_cash_closing.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T18:21:13Z


CREATE OR REPLACE FUNCTION create_cash_closing(
    p_cash_shift_id UUID,
    p_user_id INT,
    p_counted_cash NUMERIC(10, 2)
)
RETURNS UUID
LANGUAGE plpgsql
AS $$
DECLARE
    v_cash_closing_id UUID;
BEGIN
    -- cash_shift_id is UNIQUE: a second closing of the same shift fails with 23505
    INSERT INTO cash_closings (cash_shift_id, counted_cash, user_id, closed_at)
    VALUES (p_cash_shift_id, p_counted_cash, p_user_id, clock_timestamp())
    RETURNING id INTO v_cash_closing_id;

    RETURN v_cash_closing_id;
END
$$;
