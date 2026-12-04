-- Path: Inventory.System.Database/functions/R__update_product_stock.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T17:19:45Z

CREATE OR REPLACE FUNCTION update_product_stock(
    p_product_id INT,
    p_previous_stock INT,
    p_new_stock INT
)
RETURNS BOOLEAN
LANGUAGE plpgsql
AS $$
BEGIN
    -- Only from the stock read with lock_products_stock: FALSE means the caller did not lock the row (ADR-022)
    UPDATE products
    SET stock_quantity = p_new_stock
    WHERE id = p_product_id
        AND stock_quantity = p_previous_stock;

    RETURN FOUND;
END
$$;
