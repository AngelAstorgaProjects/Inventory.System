-- Path: Inventory.System.Database/functions/R__complete_report_schedule_run.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T10:58:52Z

CREATE OR REPLACE FUNCTION complete_report_schedule_run(
    p_id UUID,
    p_next_run_at TIMESTAMPTZ
)
RETURNS VOID
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE report_schedules
    SET next_run_at = p_next_run_at,
        last_failed_at = NULL,
        last_error = NULL,
        updated_at = NOW()
    WHERE id = p_id;
END
$$;
