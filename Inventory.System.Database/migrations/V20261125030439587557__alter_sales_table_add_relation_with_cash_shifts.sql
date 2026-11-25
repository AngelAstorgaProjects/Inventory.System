-- Path: Inventory.System.Database/migrations/V20261125030439587557__alter_sales_table_add_relation_with_cash_shifts.sql
-- Author: AngelAstorga08
-- Created at: 2026-11-25T03:04:39Z

ALTER TABLE sales
    ADD COLUMN cash_shift_id UUID NOT NULL REFERENCES cash_shifts(id);
