-- Path: Inventory.System.Database/functions/R__save_push_subscription.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T19:29:21Z

CREATE OR REPLACE FUNCTION save_push_subscription(
    p_user_id INT,
    p_endpoint VARCHAR(2048),
    p_p256dh VARCHAR(200),
    p_auth VARCHAR(100)
)
RETURNS VOID
LANGUAGE plpgsql
AS $$
BEGIN
    -- The same browser subscribing again (or after another user signed in on it) keeps one row, owned by the last user
    INSERT INTO push_subscriptions (user_id, endpoint, p256dh, auth)
    VALUES (p_user_id, p_endpoint, p_p256dh, p_auth)
    ON CONFLICT (endpoint) DO UPDATE
    SET user_id = EXCLUDED.user_id,
        p256dh = EXCLUDED.p256dh,
        auth = EXCLUDED.auth;
END
$$;
