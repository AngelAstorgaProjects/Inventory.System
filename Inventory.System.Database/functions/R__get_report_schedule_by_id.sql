-- Path: Inventory.System.Database/functions/R__get_report_schedule_by_id.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T10:58:49Z

CREATE OR REPLACE FUNCTION get_report_schedule_by_id(
    p_id UUID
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
STABLE
AS $$
BEGIN
    RETURN QUERY
    SELECT s.id, s.user_id, s.cron_expression, s.time_zone, s.is_active, s.next_run_at, s.last_failed_at, s.last_error
    FROM report_schedules s
    WHERE s.id = p_id;
END
$$;
