-- Path: Inventory.System.Database/functions/R__create_sale_item.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T19:05:58Z

-- p_catalog_price is new; without the drop the old signature would stay as an overload
DROP FUNCTION IF EXISTS create_sale_item(UUID, INT, INT, NUMERIC);

CREATE OR REPLACE FUNCTION create_sale_item(
    p_sale_id UUID,
    p_product_id INT,
    p_quantity INT,
    p_price NUMERIC(10, 2),
    p_catalog_price NUMERIC(10, 2)
)
RETURNS UUID
LANGUAGE plpgsql
AS $$
DECLARE
    v_sale_item_id UUID;
BEGIN
    -- p_price is the product price read with its row locked: later price changes never touch this sale.
    -- In a sale made offline it is the price that was charged, and p_catalog_price the one of the locked row
    INSERT INTO sale_items (sale_id, product_id, quantity, price, catalog_price)
    VALUES (p_sale_id, p_product_id, p_quantity, p_price, p_catalog_price)
    RETURNING id INTO v_sale_item_id;

    RETURN v_sale_item_id;
END
$$;
