-- Path: Inventory.System.Database/functions/R__lock_cash_register.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T18:21:11Z


CREATE OR REPLACE FUNCTION lock_cash_register()
RETURNS VOID
LANGUAGE plpgsql
AS $$
BEGIN
    -- The store has one register, and "open" is derived from cash_closings, so no constraint can forbid two open shifts.
    -- Every opening takes this lock before checking, so two openings run one after the other. It lasts until the
    -- transaction ends. The key is arbitrary but must never change.
    PERFORM pg_advisory_xact_lock(20261204);
END
$$;
