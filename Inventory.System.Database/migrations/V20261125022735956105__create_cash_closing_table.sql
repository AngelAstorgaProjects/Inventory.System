-- Path: Inventory.System.Database/migrations/V20261125022735956105__create_cash_closing_table.sql
-- Author: AngelAstorga08
-- Created at: 2026-11-25T02:27:35Z

CREATE TABLE IF NOT EXISTS cash_closings (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    cash_shift_id UUID NOT NULL UNIQUE REFERENCES cash_shifts(id),
    counted_cash DECIMAL(10, 2) NOT NULL,
    user_id INT NOT NULL REFERENCES users(id),
    closed_at TIMESTAMPTZ NOT NULL,

    CONSTRAINT ck_cash_closings_counted_cash_nonnegative CHECK (counted_cash >= 0)
);
