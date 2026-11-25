-- Path: Inventory.System.Database/migrations/V20261125030311116485__create_report_schedules_table.sql
-- Author: AngelAstorga08
-- Created at: 2026-11-25T03:03:11Z

    CREATE TABLE IF NOT EXISTS report_schedules (
        id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
        user_id INT NOT NULL REFERENCES users(id),
        report_type VARCHAR(255) NOT NULL,
        cron_expression VARCHAR(255) NOT NULL,
        time_zone VARCHAR(255) NOT NULL,
        parameters JSONB,
        is_active BOOLEAN DEFAULT true,
        created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
        updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
    );
