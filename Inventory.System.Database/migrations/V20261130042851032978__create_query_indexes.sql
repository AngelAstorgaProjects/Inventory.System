-- Path: Inventory.System.Database/migrations/V20261130042851032978__create_query_indexes.sql
-- Author: AngelAstorga08
-- Created at: 2026-11-30T04:28:51Z


CREATE INDEX ix_sales_cash_shift_id ON sales (cash_shift_id);

CREATE INDEX ix_sales_created_at ON sales (created_at);

CREATE INDEX ix_sale_items_sale_id ON sale_items (sale_id);

CREATE INDEX ix_stock_movements_product_id ON stock_movements (product_id);
