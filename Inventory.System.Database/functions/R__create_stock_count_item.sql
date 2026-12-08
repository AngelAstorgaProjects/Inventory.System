-- Path: Inventory.System.Database/functions/R__create_stock_count_item.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-07T19:18:52Z

CREATE OR REPLACE FUNCTION create_stock_count_item(
    p_stock_count_id UUID,
    p_product_id INT,
    p_expected_stock INT,
    p_counted_stock INT
)
RETURNS UUID
LANGUAGE plpgsql
AS $$
DECLARE
    v_stock_count_item_id UUID;
BEGIN
    -- p_expected_stock is the stock read with the product row locked: later movements never change the difference
    INSERT INTO stock_count_items (stock_count_id, product_id, expected_stock, counted_stock)
    VALUES (p_stock_count_id, p_product_id, p_expected_stock, p_counted_stock)
    RETURNING id INTO v_stock_count_item_id;

    RETURN v_stock_count_item_id;
END
$$;
