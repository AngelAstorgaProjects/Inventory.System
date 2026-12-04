-- Path: Inventory.System.Database/functions/R__delete_push_subscription.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T19:29:21Z

CREATE OR REPLACE FUNCTION delete_push_subscription(
    p_endpoint VARCHAR(2048),
    p_user_id INT
)
RETURNS VOID
LANGUAGE plpgsql
AS $$
BEGIN
    -- p_user_id NULL is the API removing an expired subscription; otherwise a user removes only their own
    DELETE FROM push_subscriptions
    WHERE endpoint = p_endpoint
        AND (p_user_id IS NULL OR user_id = p_user_id);
END
$$;
