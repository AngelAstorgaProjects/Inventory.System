-- Path: Inventory.System.Database/functions/R__lock_due_report_schedule.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T10:58:51Z

CREATE OR REPLACE FUNCTION lock_due_report_schedule(
    p_id UUID,
    p_now TIMESTAMPTZ
)
RETURNS TABLE
(
    id UUID,
    user_id INT,
    cron_expression VARCHAR(255),
    time_zone VARCHAR(255),
    is_active BOOLEAN,
    next_run_at TIMESTAMP WITH TIME ZONE,
    last_failed_at TIMESTAMP WITH TIME ZONE,
    last_error VARCHAR(500)
)
LANGUAGE plpgsql
AS $$
BEGIN
    -- No row when another run holds it or already sent it, so a report is not sent twice
    RETURN QUERY
    SELECT s.id, s.user_id, s.cron_expression, s.time_zone, s.is_active, s.next_run_at, s.last_failed_at, s.last_error
    FROM report_schedules s
    WHERE s.id = p_id AND s.is_active AND s.next_run_at <= p_now
    FOR UPDATE SKIP LOCKED;
END
$$;
