-- Path: Inventory.System.Database/functions/R__create_user.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T12:35:34Z

CREATE OR REPLACE FUNCTION create_user(
    p_username VARCHAR(50),
    p_name VARCHAR(100),
    p_last_name VARCHAR(100),
    p_email VARCHAR(100),
    p_role SMALLINT,
    p_password_hash VARCHAR(255)
)
RETURNS INT
LANGUAGE plpgsql
AS $$
DECLARE
    v_user_id INT;
BEGIN
    INSERT INTO users (username, name, last_name, email, role, password_hash)
    VALUES (p_username, p_name, p_last_name, p_email, p_role, p_password_hash)
    RETURNING id INTO v_user_id;

    RETURN v_user_id;
END
$$;
