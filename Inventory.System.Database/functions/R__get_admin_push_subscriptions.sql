-- Path: Inventory.System.Database/functions/R__get_admin_push_subscriptions.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T19:29:22Z

CREATE OR REPLACE FUNCTION get_admin_push_subscriptions()
RETURNS TABLE
(
    endpoint VARCHAR(2048),
    p256dh VARCHAR(200),
    auth VARCHAR(100)
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    -- Read when sending, so a user who stopped being an active administrator gets nothing
    RETURN QUERY
    SELECT s.endpoint, s.p256dh, s.auth
    FROM push_subscriptions s
    JOIN users u ON u.id = s.user_id
    WHERE u.role = 0 AND u.is_active;
END
$$;
