-- Path: Inventory.System.Database/migrations/V20261208104448041807__alter_report_schedules_next_run_and_last_failure.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-08T10:44:48Z

ALTER TABLE report_schedules
    ADD COLUMN next_run_at TIMESTAMPTZ NOT NULL,
    -- The failure of the last run; both are null when it succeeded or has not run yet
    ADD COLUMN last_failed_at TIMESTAMPTZ,
    ADD COLUMN last_error VARCHAR(500),
    ADD CONSTRAINT ck_report_schedules_last_failure_complete
        CHECK (num_nonnulls(last_failed_at, last_error) IN (0, 2)),
    -- Two schedules with the same frequency would send the same report
    ADD CONSTRAINT uq_report_schedules_type_cron UNIQUE (report_type, cron_expression);
