-- Path: Inventory.System.Database/migrations/V20261207185736329241__create_stock_counts_tables.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-07T18:57:36Z

CREATE TABLE stock_counts (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id INT NOT NULL REFERENCES users(id),
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- The status is derived: equal stocks match, different stocks are pending until resolved_at is set.
CREATE TABLE stock_count_items (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    stock_count_id UUID NOT NULL REFERENCES stock_counts(id),
    product_id INT NOT NULL REFERENCES products(id),
    expected_stock INT NOT NULL,
    counted_stock INT NOT NULL,
    resolved_at TIMESTAMPTZ,
    resolved_by INT REFERENCES users(id),
    resolution_reason VARCHAR(500),
    -- Null when the difference was resolved without an adjustment
    stock_movement_id UUID UNIQUE REFERENCES stock_movements(id),

    CONSTRAINT uq_stock_count_items_count_product UNIQUE (stock_count_id, product_id),
    CONSTRAINT ck_stock_count_items_expected_stock_nonnegative CHECK (expected_stock >= 0),
    CONSTRAINT ck_stock_count_items_counted_stock_nonnegative CHECK (counted_stock >= 0),
    CONSTRAINT ck_stock_count_items_resolution_complete
        CHECK (num_nonnulls(resolved_at, resolved_by, resolution_reason) IN (0, 3)),
    CONSTRAINT ck_stock_count_items_resolved_has_difference
        CHECK (resolved_at IS NULL OR counted_stock <> expected_stock),
    CONSTRAINT ck_stock_count_items_movement_requires_resolution
        CHECK (stock_movement_id IS NULL OR resolved_at IS NOT NULL)
);
