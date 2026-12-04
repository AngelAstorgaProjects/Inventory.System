-- Path: Inventory.System.Database/functions/R__update_product.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T07:44:52Z

CREATE OR REPLACE FUNCTION update_product(
    p_product_id INT,
    p_name VARCHAR(100),
    p_unit_price NUMERIC(10, 2),
    p_barcode VARCHAR(50)
)
RETURNS BOOLEAN
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE products
    SET name = p_name,
        unit_price = p_unit_price,
        barcode = p_barcode
    WHERE id = p_product_id;

    RETURN FOUND;
END
$$;
