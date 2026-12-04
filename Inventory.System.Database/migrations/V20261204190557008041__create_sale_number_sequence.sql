-- Path: Inventory.System.Database/migrations/V20261204190557008041__create_sale_number_sequence.sql
-- Author: AngelAstorga08
-- Created at: 2026-12-04T19:05:56Z

-- Source of the sale number (folio). A rolled back sale consumes its number, so there can be gaps; numbers are never reused.
CREATE SEQUENCE sale_number_seq AS BIGINT START WITH 1;
