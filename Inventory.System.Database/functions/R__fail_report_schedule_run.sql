-- Path: Inventory.System.Database/functions/R__fail_report_schedule_run.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T10:58:52Z

CREATE OR REPLACE FUNCTION fail_report_schedule_run(
    p_id UUID,
    p_failed_at TIMESTAMPTZ,
    p_error VARCHAR(500)
)
RETURNS VOID
LANGUAGE plpgsql
AS $$
BEGIN
    -- next_run_at stays, so the next run tries again. A schedule edited, deactivated or sent meanwhile is left as it is.
    UPDATE report_schedules
    SET last_failed_at = p_failed_at,
        last_error = p_error,
        updated_at = NOW()
    WHERE id = p_id AND is_active AND next_run_at <= p_failed_at;
END
$$;
