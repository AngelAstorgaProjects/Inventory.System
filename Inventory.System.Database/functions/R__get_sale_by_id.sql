-- Path: Inventory.System.Database/functions/R__get_sale_by_id.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T19:05:58Z

-- The return type changed (marks of the sales made offline); CREATE OR REPLACE cannot change it
DROP FUNCTION IF EXISTS get_sale_by_id(UUID);

CREATE FUNCTION get_sale_by_id(
    p_sale_id UUID
)
RETURNS TABLE
(
    id UUID,
    sale_number VARCHAR(50),
    user_id INT,
    user_full_name TEXT,
    cash_shift_id UUID,
    payment_method SMALLINT,
    total_amount NUMERIC(10, 2),
    amount_received NUMERIC(10, 2),
    change_given NUMERIC(10, 2),
    created_at TIMESTAMP WITH TIME ZONE,
    synced_at TIMESTAMP WITH TIME ZONE,
    is_late BOOLEAN,
    has_price_change BOOLEAN,
    has_inactive_product BOOLEAN,
    sold_at_adjusted BOOLEAN
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    RETURN QUERY
    SELECT
        s.id,
        s.sale_number,
        s.user_id,
        u.name || ' ' || u.last_name AS user_full_name,
        s.cash_shift_id,
        s.payment_method,
        s.total_amount,
        s.amount_received,
        s.change_given,
        s.created_at,
        s.synced_at,
        COALESCE(s.synced_at > c.closed_at, FALSE) AS is_late,
        EXISTS (SELECT 1 FROM sale_items si WHERE si.sale_id = s.id AND si.catalog_price <> si.price) AS has_price_change,
        s.has_inactive_product,
        s.sold_at_adjusted
    FROM sales s
    JOIN users u ON u.id = s.user_id
    LEFT JOIN cash_closings c ON c.cash_shift_id = s.cash_shift_id
    WHERE s.id = p_sale_id;
END
$$;
