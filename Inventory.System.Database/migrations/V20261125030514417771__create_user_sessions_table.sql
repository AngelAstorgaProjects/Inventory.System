-- Path: Inventory.System.Database/migrations/V20261125030514417771__create_user_sessions_table.sql
-- Author: AngelAstorga08
-- Created at: 2026-11-25T03:05:14Z

    CREATE TABLE IF NOT EXISTS user_sessions (
        id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
        user_id INT NOT NULL REFERENCES users(id),
        refresh_token_hash VARCHAR(255) NOT NULL UNIQUE,
        expires_at TIMESTAMPTZ NOT NULL,
        revoked_at TIMESTAMPTZ,
        created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
        updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
    );
