-- Path: Inventory.System.Database/functions/R__create_sale_item.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T19:05:58Z

CREATE OR REPLACE FUNCTION create_sale_item(
    p_sale_id UUID,
    p_product_id INT,
    p_quantity INT,
    p_price NUMERIC(10, 2)
)
RETURNS UUID
LANGUAGE plpgsql
AS $$
DECLARE
    v_sale_item_id UUID;
BEGIN
    -- p_price is the product price read with its row locked: later price changes never touch this sale
    INSERT INTO sale_items (sale_id, product_id, quantity, price)
    VALUES (p_sale_id, p_product_id, p_quantity, p_price)
    RETURNING id INTO v_sale_item_id;

    RETURN v_sale_item_id;
END
$$;
