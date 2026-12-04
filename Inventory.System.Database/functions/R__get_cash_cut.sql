-- Path: Inventory.System.Database/functions/R__get_cash_cut.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T18:21:14Z


CREATE OR REPLACE FUNCTION get_cash_cut(
    p_cash_shift_id UUID,
    p_from TIMESTAMPTZ,
    p_to TIMESTAMPTZ
)
RETURNS TABLE
(
    product_id INT,
    product_name VARCHAR(100),
    quantity BIGINT,
    amount NUMERIC(14, 2)
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    -- Amounts use the price stored in each sale item, not the current product price.
    -- p_from is inclusive and p_to exclusive on the sale date.
    RETURN QUERY
    SELECT
        p.id,
        p.name,
        SUM(si.quantity)::BIGINT,
        SUM(si.quantity * si.price)::NUMERIC(14, 2)
    FROM sales sa
    JOIN sale_items si ON si.sale_id = sa.id
    JOIN products p ON p.id = si.product_id
    WHERE (p_cash_shift_id IS NULL OR sa.cash_shift_id = p_cash_shift_id)
        AND (p_from IS NULL OR sa.created_at >= p_from)
        AND (p_to IS NULL OR sa.created_at < p_to)
    GROUP BY p.id, p.name
    ORDER BY 4 DESC, p.name;
END
$$;
