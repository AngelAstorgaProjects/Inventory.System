-- Path: Inventory.System.Database/functions/R__get_product_by_id.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T08:07:49Z

CREATE OR REPLACE FUNCTION get_product_by_id(
    p_product_id INT
)
RETURNS TABLE
(
    id INT,
    name VARCHAR(100),
    unit_price NUMERIC(10, 2),
    stock_quantity INT,
    barcode VARCHAR(50),
    is_active BOOLEAN,
    created_at TIMESTAMP WITH TIME ZONE,
    updated_at TIMESTAMP WITH TIME ZONE
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    RETURN QUERY
    SELECT 
        p.id,
        p.name,
        p.unit_price,
        p.stock_quantity,
        p.barcode,
        p.is_active,
        p.created_at,
        p.updated_at
    FROM products p
    WHERE p.id = p_product_id;
END
$$;