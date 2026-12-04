-- Path: Inventory.System.Database/functions/R__get_paginated_products.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T07:46:59Z

CREATE OR REPLACE FUNCTION get_paginated_products(
    p_page INT,
    p_page_size INT,
    p_search TEXT,
    p_is_active BOOLEAN, 
    p_order_by TEXT,
    p_order_direction TEXT
)
RETURNS TABLE
(
    id INT,
    name VARCHAR(100),
    unit_price NUMERIC(10, 2),
    stock_quantity INT,
    barcode VARCHAR(50),
    is_active BOOLEAN,
    total_count BIGINT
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
        COUNT(*) OVER() AS total_count
    FROM products p
    WHERE (p_search IS NULL OR p.name ILIKE '%' || p_search || '%' 
        OR p.barcode ILIKE '%' || p_search || '%')
        AND (p_is_active IS NULL OR p.is_active = p_is_active)
    ORDER BY
        CASE WHEN LOWER(p_order_by) = 'name' AND LOWER(p_order_direction) = 'ascending' THEN p.name END ASC,
        CASE WHEN LOWER(p_order_by) = 'name' AND LOWER(p_order_direction) = 'descending' THEN p.name END DESC,
        CASE WHEN LOWER(p_order_by) = 'unitprice' AND LOWER(p_order_direction) = 'ascending' THEN p.unit_price END ASC,
        CASE WHEN LOWER(p_order_by) = 'unitprice' AND LOWER(p_order_direction) = 'descending' THEN p.unit_price END DESC,
        CASE WHEN LOWER(p_order_by) = 'stockquantity' AND LOWER(p_order_direction) = 'ascending' THEN p.stock_quantity END ASC,
        CASE WHEN LOWER(p_order_by) = 'stockquantity' AND LOWER(p_order_direction) = 'descending' THEN p.stock_quantity END DESC,
        p.created_at DESC,
        p.id DESC
    LIMIT p_page_size OFFSET (p_page - 1) * p_page_size;
END
$$;

