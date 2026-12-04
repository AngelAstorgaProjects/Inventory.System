-- Path: Inventory.System.Database/functions/R__lock_products_stock.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T16:50:59Z

CREATE OR REPLACE FUNCTION lock_products_stock(
    p_product_ids INT[]
)
RETURNS TABLE
(
    id INT,
    stock_quantity INT,
    is_active BOOLEAN
)
LANGUAGE plpgsql
AS $$
BEGIN
    -- Rows are locked in id order so two operations on the same products never deadlock.
    RETURN QUERY
    SELECT
        p.id,
        p.stock_quantity,
        p.is_active
    FROM products p
    WHERE p.id = ANY(p_product_ids)
    ORDER BY p.id
    FOR UPDATE;
END
$$;
