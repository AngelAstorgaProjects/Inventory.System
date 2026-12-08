-- Path: Inventory.System.Database/functions/R__get_sale_items_by_sale_id.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T19:05:58Z

-- The return type changed (catalog_price); CREATE OR REPLACE cannot change it
DROP FUNCTION IF EXISTS get_sale_items_by_sale_id(UUID);

CREATE FUNCTION get_sale_items_by_sale_id(
    p_sale_id UUID
)
RETURNS TABLE
(
    product_id INT,
    product_name VARCHAR(100),
    quantity INT,
    price NUMERIC(10, 2),
    catalog_price NUMERIC(10, 2),
    stock_movement_id UUID,
    previous_stock INT,
    new_stock INT
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    -- A sale has one item per product, and each item one sale movement of that product
    RETURN QUERY
    SELECT
        si.product_id,
        p.name,
        si.quantity,
        si.price,
        si.catalog_price,
        m.id,
        m.previous_stock,
        m.new_stock
    FROM sale_items si
    JOIN products p ON p.id = si.product_id
    LEFT JOIN stock_movements m ON m.sale_id = si.sale_id AND m.product_id = si.product_id
    WHERE si.sale_id = p_sale_id
    ORDER BY si.created_at, p.name;
END
$$;
