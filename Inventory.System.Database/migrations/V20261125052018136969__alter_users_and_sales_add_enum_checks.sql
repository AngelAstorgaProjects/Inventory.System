-- Path: Inventory.System.Database/migrations/V20261125052018136969__alter_users_and_sales_add_enum_checks.sql
-- Author: AngelAstorga08
-- Created at: 2026-11-25T05:20:18Z

ALTER TABLE users
    ADD CONSTRAINT ck_users_role_valid CHECK (role IN (0, 1));

ALTER TABLE sales
    ADD CONSTRAINT ck_sales_payment_method_valid CHECK (payment_method = 0);
