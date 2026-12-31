\set ON_ERROR_STOP on
BEGIN;
SET LOCAL lock_timeout = '5s';
SET LOCAL statement_timeout = '40s';
SET LOCAL search_path = pg_catalog, public;
SELECT pg_advisory_xact_lock(97142201);
\ir 001_cars.sql
\ir reference.sql
\ir reference.sql
\ir verify.sql
ROLLBACK;
SELECT schemaname,count(*) AS tables FROM pg_tables
WHERE schemaname IN ('auth','clinic','clinical','audit') GROUP BY 1 ORDER BY 1;
