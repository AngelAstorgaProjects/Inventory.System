-- Path: Inventory.System.Database/migrations/V20261204192921086733__create_push_subscriptions_table.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T19:29:21Z

-- One row per browser that accepted notifications. The endpoint identifies the browser, so it is unique.
CREATE TABLE push_subscriptions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id INT NOT NULL REFERENCES users(id),
    endpoint VARCHAR(2048) NOT NULL UNIQUE,
    p256dh VARCHAR(200) NOT NULL,
    auth VARCHAR(100) NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX ix_push_subscriptions_user_id ON push_subscriptions (user_id);
