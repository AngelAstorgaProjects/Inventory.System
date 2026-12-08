-- Path: Inventory.System.Database/functions/R__get_due_report_schedule_ids.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T10:58:51Z

CREATE OR REPLACE FUNCTION get_due_report_schedule_ids(
    p_now TIMESTAMPTZ
)
RETURNS TABLE (id UUID)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    RETURN QUERY
    SELECT s.id
    FROM report_schedules s
    WHERE s.is_active AND s.next_run_at <= p_now
    ORDER BY s.next_run_at, s.id;
END
$$;
