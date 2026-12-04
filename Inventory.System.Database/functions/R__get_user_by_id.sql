-- Path: Inventory.System.Database/functions/R__get_user_by_id.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T12:35:33Z

CREATE OR REPLACE FUNCTION get_user_by_id(
    p_user_id INT
)
RETURNS TABLE
(
    id INT,
    username VARCHAR(50),
    name VARCHAR(100),
    last_name VARCHAR(100),
    email VARCHAR(100),
    role SMALLINT,
    is_active BOOLEAN,
    created_at TIMESTAMP WITH TIME ZONE,
    updated_at TIMESTAMP WITH TIME ZONE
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
        u.email,
        u.role,
        u.is_active,
        u.created_at,
        u.updated_at
    FROM users u
    WHERE u.id = p_user_id;
END
$$;
