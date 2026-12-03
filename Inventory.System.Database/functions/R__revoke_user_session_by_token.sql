-- Path: Inventory.System.Database/functions/R__revoke_user_session_by_token.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-01T17:15:52Z

CREATE OR REPLACE FUNCTION revoke_user_session_by_token(
    p_refresh_token_hash VARCHAR
)
RETURNS VOID
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE user_sessions
    SET revoked_at = NOW()
    WHERE refresh_token_hash = p_refresh_token_hash
    AND revoked_at IS NULL; 
END
$$;
