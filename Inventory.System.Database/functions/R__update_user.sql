-- Path: Inventory.System.Database/functions/R__update_user.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T12:35:34Z

CREATE OR REPLACE FUNCTION update_user(
    p_user_id INT,
    p_username VARCHAR(50),
    p_name VARCHAR(100),
    p_last_name VARCHAR(100),
    p_email VARCHAR(100),
    p_role SMALLINT,
    p_password_hash VARCHAR(255)
)
RETURNS BOOLEAN
LANGUAGE plpgsql
AS $$
BEGIN
    -- A NULL password hash keeps the current password
    UPDATE users
    SET username = p_username,
        name = p_name,
        last_name = p_last_name,
        email = p_email,
        role = p_role,
        password_hash = COALESCE(p_password_hash, password_hash)
    WHERE id = p_user_id;

    RETURN FOUND;
END
$$;
