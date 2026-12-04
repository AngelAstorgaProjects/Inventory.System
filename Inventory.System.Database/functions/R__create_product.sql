-- Path: Inventory.System.Database/functions/R__create_product.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T07:34:57Z

CREATE OR REPLACE FUNCTION create_product(
    p_name VARCHAR(100),
    p_unit_price NUMERIC(10, 2),
    p_barcode VARCHAR(50)
)
RETURNS INT
LANGUAGE plpgsql
AS $$
DECLARE
    v_product_id INT;
BEGIN
    -- Stock starts at 0; it only changes through inventory entries that record a movement
    INSERT INTO products (name, unit_price, stock_quantity, barcode)
    VALUES (p_name, p_unit_price, 0, p_barcode)
    RETURNING id INTO v_product_id;

    RETURN v_product_id;
END
$$;
