-- Path: Inventory.System.Database/migrations/V20261204165059164618__alter_stock_movements_reason_length.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T16:50:59Z

ALTER TABLE stock_movements
    ALTER COLUMN reason TYPE VARCHAR(500);
