-- Path: Inventory.System.Database/functions/R__create_user_session.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-01T17:11:47Z

CREATE OR REPLACE FUNCTION create_user_session(
    p_user_id INT,
    p_refresh_token_hash VARCHAR,
    p_expires_at TIMESTAMP WITH TIME ZONE
)
RETURNS VOID
LANGUAGE plpgsql
AS $$
BEGIN
    INSERT INTO user_sessions (user_id, refresh_token_hash, expires_at)
    VALUES (p_user_id, p_refresh_token_hash, p_expires_at);
END
$$;
