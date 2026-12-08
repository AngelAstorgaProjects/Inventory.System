-- Path: Inventory.System.Database/migrations/V20261208004923065344__create_stock_movements_created_at_index.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T00:49:23Z


CREATE INDEX ix_stock_movements_created_at ON stock_movements (created_at);
