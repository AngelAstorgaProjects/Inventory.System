-- Path: Inventory.System.Database/functions/R__lock_stock_count.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-07T21:26:40Z

CREATE OR REPLACE FUNCTION lock_stock_count(
    p_stock_count_id UUID
)
RETURNS BOOLEAN
LANGUAGE plpgsql
AS $$
BEGIN
    -- Resolving locks this row first, so two resolutions of the same count run one after the other.
    -- FALSE means the count does not exist.
    PERFORM 1
    FROM stock_counts c
    WHERE c.id = p_stock_count_id
    FOR UPDATE;

    RETURN FOUND;
END
$$;
