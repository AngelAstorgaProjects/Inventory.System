-- Path: Inventory.System.Database/functions/R__set_product_is_active.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T08:09:24Z

CREATE OR REPLACE FUNCTION set_product_is_active(
    p_product_id INT,
    p_is_active BOOLEAN
)
RETURNS BOOLEAN
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE products
    SET is_active = p_is_active
    WHERE id = p_product_id;

    RETURN FOUND;
END
$$;
