-- Path: Inventory.System.Database/functions/R__get_low_stock_products.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T09:38:07Z

CREATE OR REPLACE FUNCTION get_low_stock_products(
    p_low_stock_max INT,
    p_limit INT
)
RETURNS TABLE
(
    id INT,
    name VARCHAR(100),
    stock_quantity INT
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    RETURN QUERY
    SELECT
        p.id,
        p.name,
        p.stock_quantity
    FROM products p
    WHERE p.is_active
        AND p.stock_quantity <= p_low_stock_max
    ORDER BY p.stock_quantity, p.name, p.id
    LIMIT p_limit;
END
$$;
