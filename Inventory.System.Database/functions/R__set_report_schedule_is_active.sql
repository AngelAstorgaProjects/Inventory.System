-- Path: Inventory.System.Database/functions/R__set_report_schedule_is_active.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T10:58:50Z

CREATE OR REPLACE FUNCTION set_report_schedule_is_active(
    p_id UUID,
    p_is_active BOOLEAN,
    p_next_run_at TIMESTAMPTZ
)
RETURNS BOOLEAN
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE report_schedules
    SET is_active = p_is_active,
        next_run_at = p_next_run_at,
        last_failed_at = NULL,
        last_error = NULL,
        updated_at = NOW()
    WHERE id = p_id;

    RETURN FOUND;
END
$$;
