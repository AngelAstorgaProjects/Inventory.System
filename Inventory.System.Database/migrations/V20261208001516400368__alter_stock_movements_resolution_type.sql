-- Path: Inventory.System.Database/migrations/V20261208001516400368__alter_stock_movements_resolution_type.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T00:15:16Z

ALTER TABLE stock_movements
    DROP CONSTRAINT ck_stock_movements_movement_type_valid,
    ADD CONSTRAINT ck_stock_movements_movement_type_valid CHECK (movement_type IN (0, 1, 2, 3));
