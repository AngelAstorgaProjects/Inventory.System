-- Path: Inventory.System.Database/migrations/V20261201171030618416__create_user_sessions_updated_at_trigger.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-01T17:10:30Z

CREATE TRIGGER trg_user_sessions_set_updated_at
    BEFORE UPDATE ON user_sessions
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();
