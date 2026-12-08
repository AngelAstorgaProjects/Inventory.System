-- Path: Inventory.System.Database/functions/R__update_report_schedule.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T10:58:50Z

CREATE OR REPLACE FUNCTION update_report_schedule(
    p_id UUID,
    p_cron_expression VARCHAR(255),
    p_time_zone VARCHAR(255),
    p_next_run_at TIMESTAMPTZ
)
RETURNS BOOLEAN
LANGUAGE plpgsql
AS $$
BEGIN
    -- The last failure belongs to the previous settings
    UPDATE report_schedules
    SET cron_expression = p_cron_expression,
        time_zone = p_time_zone,
        next_run_at = p_next_run_at,
        last_failed_at = NULL,
        last_error = NULL,
        updated_at = NOW()
    WHERE id = p_id;

    RETURN FOUND;
END
$$;
