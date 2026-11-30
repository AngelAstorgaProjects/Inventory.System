-- Path: Inventory.System.Database/migrations/V20261129232303040795__alter_stock_movements_type_and_report_schedules_is_active.sql
-- Author: AngelAstorga08
-- Created at: 2026-11-29T23:23:03Z

ALTER TABLE stock_movements
    ALTER COLUMN movement_type TYPE SMALLINT
    USING movement_type::SMALLINT;

ALTER TABLE stock_movements
    ADD CONSTRAINT ck_stock_movements_movement_type_valid CHECK (movement_type IN (0, 1, 2));

ALTER TABLE report_schedules
    ALTER COLUMN is_active SET NOT NULL;
