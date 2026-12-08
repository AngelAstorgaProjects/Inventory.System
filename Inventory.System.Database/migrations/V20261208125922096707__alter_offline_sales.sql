-- Path: Inventory.System.Database/migrations/V20261208125922096707__alter_offline_sales.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T12:59:22Z

-- A sale made offline is registered even if the stock ran out meanwhile, so stock can be negative (ADR-028).
-- Online sales are still refused by the API.
ALTER TABLE products DROP CONSTRAINT ck_products_stock_nonnegative;

-- Only a sale or an entry can leave negative stock: an adjustment sets what was counted
ALTER TABLE stock_movements
    DROP CONSTRAINT ck_stock_movements_previous_stock_nonnegative,
    DROP CONSTRAINT ck_stock_movements_new_stock_nonnegative,
    ADD CONSTRAINT ck_stock_movements_new_stock_valid CHECK (new_stock >= 0 OR movement_type IN (0, 2));

ALTER TABLE stock_count_items DROP CONSTRAINT ck_stock_count_items_expected_stock_nonnegative;

-- synced_at and catalog_price are null for sales registered online
ALTER TABLE sales
    ADD COLUMN synced_at TIMESTAMPTZ,
    ADD COLUMN has_inactive_product BOOLEAN NOT NULL DEFAULT FALSE,
    ADD COLUMN sold_at_adjusted BOOLEAN NOT NULL DEFAULT FALSE;

ALTER TABLE sale_items ADD COLUMN catalog_price NUMERIC(10, 2);
