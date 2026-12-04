-- Path: Inventory.System.Database/functions/R__get_paginated_users.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T12:35:33Z

CREATE OR REPLACE FUNCTION get_paginated_users(
    p_page INT,
    p_page_size INT,
    p_search TEXT,
    p_role SMALLINT,
    p_is_active BOOLEAN,
    p_order_by TEXT,
    p_order_direction TEXT
)
RETURNS TABLE
(
    id INT,
    username VARCHAR(50),
    name VARCHAR(100),
    last_name VARCHAR(100),
    email VARCHAR(100),
    role SMALLINT,
    is_active BOOLEAN,
    total_count BIGINT
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    RETURN QUERY
    SELECT
        u.id,
        u.username,
        u.name,
        u.last_name,
        u.email,
        u.role,
        u.is_active,
        COUNT(*) OVER() AS total_count
    FROM users u
    WHERE (p_search IS NULL OR u.username ILIKE '%' || p_search || '%'
        OR u.name ILIKE '%' || p_search || '%'
        OR u.last_name ILIKE '%' || p_search || '%'
        OR u.email ILIKE '%' || p_search || '%')
        AND (p_role IS NULL OR u.role = p_role)
        AND (p_is_active IS NULL OR u.is_active = p_is_active)
    ORDER BY
        CASE WHEN LOWER(p_order_by) = 'username' AND LOWER(p_order_direction) = 'ascending' THEN u.username END ASC,
        CASE WHEN LOWER(p_order_by) = 'username' AND LOWER(p_order_direction) = 'descending' THEN u.username END DESC,
        CASE WHEN LOWER(p_order_by) = 'name' AND LOWER(p_order_direction) = 'ascending' THEN u.name || ' ' || u.last_name END ASC,
        CASE WHEN LOWER(p_order_by) = 'name' AND LOWER(p_order_direction) = 'descending' THEN u.name || ' ' || u.last_name END DESC,
        CASE WHEN LOWER(p_order_by) = 'email' AND LOWER(p_order_direction) = 'ascending' THEN u.email END ASC,
        CASE WHEN LOWER(p_order_by) = 'email' AND LOWER(p_order_direction) = 'descending' THEN u.email END DESC,
        u.created_at DESC,
        u.id DESC
    LIMIT p_page_size OFFSET (p_page - 1) * p_page_size;
END
$$;
