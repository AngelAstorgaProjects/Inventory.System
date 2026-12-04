-- Path: Inventory.System.Database/functions/R__set_user_is_active.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T12:35:34Z

CREATE OR REPLACE FUNCTION set_user_is_active(
    p_user_id INT,
    p_is_active BOOLEAN
)
RETURNS BOOLEAN
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE users
    SET is_active = p_is_active
    WHERE id = p_user_id;

    IF NOT FOUND THEN
        RETURN FALSE;
    END IF;

    -- A deactivated user must not renew the access token with an open session
    IF NOT p_is_active THEN
        UPDATE user_sessions
        SET revoked_at = NOW()
        WHERE user_id = p_user_id
          AND revoked_at IS NULL;
    END IF;

    RETURN TRUE;
END
$$;
