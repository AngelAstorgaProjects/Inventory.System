-- Path: Inventory.System.Database/functions/R__rotate_user_session.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-01T19:02:15Z

CREATE OR REPLACE FUNCTION rotate_user_session(
    p_current_token_hash VARCHAR,
    p_new_token_hash VARCHAR
)
RETURNS TABLE
(
    user_id INT,
    name VARCHAR,
    last_name VARCHAR,
    role SMALLINT,
    expires_at TIMESTAMP WITH TIME ZONE
)
LANGUAGE plpgsql
AS $$
BEGIN
    RETURN QUERY
    UPDATE user_sessions us
    SET refresh_token_hash = p_new_token_hash
    FROM users u
    WHERE us.refresh_token_hash = p_current_token_hash
      AND us.revoked_at IS NULL
      AND us.expires_at > NOW()
      AND u.id = us.user_id
      AND u.is_active
    RETURNING
        us.user_id,
        u.name,
        u.last_name,
        u.role,
        us.expires_at;
END
$$;
