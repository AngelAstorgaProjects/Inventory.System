-- Path: Inventory.System.Database/migrations/V20261125051502976088__alter_sale_items_drop_updated_at.sql
-- Author: AngelAstorga08
-- Created at: 2026-11-25T05:15:02Z

ALTER TABLE sale_items
    DROP COLUMN updated_at;
