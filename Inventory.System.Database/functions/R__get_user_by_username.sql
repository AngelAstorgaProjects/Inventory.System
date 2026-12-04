-- Path: Inventory.System.Database/functions/R__get_user_by_username.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-01T00:09:23Z

CREATE OR REPLACE FUNCTION get_user_by_username(
    p_username TEXT
)
RETURNS TABLE
(
    id INT,
    username VARCHAR,
    name VARCHAR,
    last_name VARCHAR,
    password_hash VARCHAR,
    role SMALLINT,
    is_active BOOLEAN
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    RETURN QUERY
    SELECT
        u.id,
        u.username,
        u.name,
        u.last_name,
        u.password_hash,
        u.role,
        u.is_active
    FROM users u
    WHERE u.username = p_username;
END
$$;
