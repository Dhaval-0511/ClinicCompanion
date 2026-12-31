# CARS PostgreSQL baseline 001

This is a database-only first migration for an empty PostgreSQL 18 target. It uses psql with a direct Neon connection and an interactive password prompt. Keep credentials in a secret manager. Never place a connection URL with an embedded password in Git, shell history, Vite or these files.

| File | Purpose |
|---|---|
| 001_cars.sql | Creates four schemas, nineteen tables, indexes, constraints, two trigger functions, the btree_gist extension and two NOLOGIN privilege groups. |
| reference.sql | Seeds four Identity roles and five specialties. Safe to repeat. No login accounts. |
| verify.sql | Transaction-only assertions and temporary fixtures for an otherwise empty baseline. |
| rehearse.sql | Runs the baseline, seeds twice, checks constraints, then rolls everything back. |
| deploy.sql | Runs the same checks and commits atomically. |

Only use the wrappers on a **fresh target** with no conflicting schema or group names. The role names are cluster-wide. Run from the repository root with PGHOST, PGUSER, PGDATABASE, PGSSLMODE and PGCHANNELBINDING configured for the intended target. Use the direct endpoint for deployment. Require TLS and channel binding. Run `psql -X -W -f server/database/rehearse.sql`, check the result, then run `psql -X -W -f server/database/deploy.sql` once. A second deployment fails closed on existing objects. Never drop working schemas to replay this baseline.

## Integration contract

- The database exists independently of the API. Map the existing snake_case table and column names explicitly, including Identity UUID keys and auxiliary tables. Review the Identity model against the selected version. Refresh token hashes are 32 bytes. Link user roles separately. Only one unrevoked token per user and family is allowed, so revoke the predecessor, insert the successor and set the predecessor link in the same locked transaction.
- The first baseline uses SQL because database provisioning preceded the .NET project. Do not run EnsureCreated or generated CREATE TABLE statements over it. When implementing EF Core, compare a generated clean schema with this baseline. Establish a reviewed baseline migration and model snapshot for existing environments only after parity verification. Preserve custom SQL objects in migration scripts for fresh environments. No artificial EF migration history has been inserted.
- The database writes appointment events automatically. Set created_by for new visits, files and records, and updated_by for visit changes. Do not insert duplicate events from the API. Use xmin for concurrency. Set archive actor and timestamp together. Supply cancellation actor and timestamp together. Use storage_key as an opaque UUID.
- Follow the transaction and authorization rules in [the blueprint](../docs/Database.md). Application checks still include booking hours, leave, cutoff, active profile, role and ownership checks, file signature inspection, audit emission, email, password handling and refresh-token rotation. No runtime login, API, file storage or admin credentials are provisioned here.
- Grant cars_runtime only to a dedicated non-owner service login at API setup. It has access across clinic rows. Never give it to browsers or end users. Keep cars_audit_reader separate. The roles are permission groups with no password or login. Do not use the owner for normal application traffic.
- The baseline checks exercise constraints with sequential statements. The complete [acceptance plan](../docs/DatabaseChecks.md), including multi-connection races and restore testing, still applies. Use synthetic data until privacy and operational reviews are complete.
