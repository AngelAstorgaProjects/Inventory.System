-- Path: Inventory.System.Database/functions/R__create_report_schedule.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T10:58:49Z

CREATE OR REPLACE FUNCTION create_report_schedule(
    p_user_id INT,
    p_report_type VARCHAR(255),
    p_cron_expression VARCHAR(255),
    p_time_zone VARCHAR(255),
    p_next_run_at TIMESTAMPTZ
)
RETURNS UUID
LANGUAGE plpgsql
AS $$
DECLARE
    v_id UUID;
BEGIN
    -- One schedule per report type and frequency: a second one fails with 23505
    INSERT INTO report_schedules (user_id, report_type, cron_expression, time_zone, next_run_at)
    VALUES (p_user_id, p_report_type, p_cron_expression, p_time_zone, p_next_run_at)
    RETURNING id INTO v_id;

    RETURN v_id;
END
$$;
