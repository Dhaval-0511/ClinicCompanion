\set ON_ERROR_STOP on
\i /bootstrap/deploy.sql
\getenv service_password CARS_DB_PASSWORD
\getenv audit_password CARS_AUDIT_PASSWORD
CREATE USER clinic_api PASSWORD :'service_password' IN ROLE cars_runtime;
CREATE USER clinic_reader PASSWORD :'audit_password' IN ROLE cars_audit_reader;