-- Path: Inventory.System.Database/migrations/V20261125022001107139__create_cash_shifts_table.sql
-- Author: AngelAstorga08
-- Created at: 2026-11-25T02:20:01Z

CREATE TABLE IF NOT EXISTS cash_shifts (
        id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
        opened_by_user_id INT NOT NULL REFERENCES users(id),
        opening_balance DECIMAL(10, 2) NOT NULL,
        opened_at TIMESTAMPTZ NOT NULL,

    CONSTRAINT ck_cash_shifts_opening_balance_nonnegative CHECK (opening_balance >= 0)
);