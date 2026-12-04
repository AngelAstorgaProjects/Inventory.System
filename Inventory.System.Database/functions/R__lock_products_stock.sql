-- Path: Inventory.System.Database/functions/R__lock_products_stock.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T16:50:59Z

-- The return type changed (name and unit_price for sales); CREATE OR REPLACE cannot change it
DROP FUNCTION IF EXISTS lock_products_stock(INT[]);

CREATE FUNCTION lock_products_stock(
    p_product_ids INT[]
)
RETURNS TABLE
(
    id INT,
    name VARCHAR(100),
    unit_price NUMERIC(10, 2),
    stock_quantity INT,
    is_active BOOLEAN
)
LANGUAGE plpgsql
AS $$
BEGIN
    -- Rows are locked in id order so two operations on the same products never deadlock.
    -- A sale reads the price with the row locked, so it charges the price the row has when it is saved.
    RETURN QUERY
    SELECT
        p.id,
        p.name,
        p.unit_price,
        p.stock_quantity,
        p.is_active
    FROM products p
    WHERE p.id = ANY(p_product_ids)
    ORDER BY p.id
    FOR UPDATE;
END
$$;
