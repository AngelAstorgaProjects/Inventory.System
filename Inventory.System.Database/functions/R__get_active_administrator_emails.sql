-- Path: Inventory.System.Database/functions/R__get_active_administrator_emails.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T10:58:52Z

CREATE OR REPLACE FUNCTION get_active_administrator_emails()
RETURNS TABLE (email VARCHAR(100))
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    RETURN QUERY
    SELECT u.email
    FROM users u
    WHERE u.role = 0 AND u.is_active
    ORDER BY u.id;
END
$$;
