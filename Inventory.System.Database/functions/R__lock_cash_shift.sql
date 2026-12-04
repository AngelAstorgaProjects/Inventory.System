-- Path: Inventory.System.Database/functions/R__lock_cash_shift.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T18:21:12Z


CREATE OR REPLACE FUNCTION lock_cash_shift(
    p_cash_shift_id UUID
)
RETURNS TABLE
(
    opened_by_user_id INT,
    opening_balance NUMERIC(10, 2),
    is_closed BOOLEAN,
    cash_sales_total NUMERIC(12, 2)
)
LANGUAGE plpgsql
AS $$
DECLARE
    v_opened_by_user_id INT;
    v_opening_balance NUMERIC(10, 2);
BEGIN
    -- Closing and selling lock this row, so a sale cannot enter a shift that is being closed
    SELECT s.opened_by_user_id, s.opening_balance
    INTO v_opened_by_user_id, v_opening_balance
    FROM cash_shifts s
    WHERE s.id = p_cash_shift_id
    FOR UPDATE;

    IF NOT FOUND THEN
        RETURN;
    END IF;

    -- A separate statement after the lock: it sees the closings and sales committed while this one waited
    RETURN QUERY
    SELECT
        v_opened_by_user_id,
        v_opening_balance,
        EXISTS (SELECT 1 FROM cash_closings c WHERE c.cash_shift_id = p_cash_shift_id),
        (SELECT COALESCE(SUM(sa.total_amount), 0)::NUMERIC(12, 2)
         FROM sales sa
         WHERE sa.cash_shift_id = p_cash_shift_id AND sa.payment_method = 0);
END
$$;
