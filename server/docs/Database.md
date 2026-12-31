# CARS database blueprint

**PostgreSQL 18.7 · Neon neondb · SQL baseline 001 deployed**. See the [implementation notes](../database/README.md) for the deployed schema and EF Core handoff. The following design includes future API rules. The original deployment sequence has changed because the database was requested first.

A patient books a time with a doctor. The appointment links the two people and owns the visit record and prescription attachments. Cancelling releases the time and preserves the appointment in history. A file can only be accessed through its appointment.

This design translates [product requirements](../../docs/PDR.md), [data rules](../../docs/DESIGN.md), [coding rules](../../docs/RULES.md), [architecture](../../docs/ARCHITECTURE.md), [API requirements](../../docs/TECHNICAL_DOCUMENTATION.md), [frontend decisions](../../docs/FRONTEND_PLAN.md) and [account flows](Auth.md) into a proposal. The original requirements remain unchanged. The [verification plan](DatabaseChecks.md) defines what must pass before rollout.

## 1. Decisions to review before the first migration

| Decision | Proposed default and consequence |
|---|---|
| Database and tooling | Use PostgreSQL 18, ASP.NET Core Identity, EF Core and the matching Npgsql provider. The proposed .NET 10 stack updates the earlier .NET 8 plan. The model is provider-specific where noted. EF Core migrations will own schema changes. |
| Patient identity | Allow a walk-in to have a patient profile without a login. Link an account only after identity verification. Never auto-merge by phone, email or name. This relaxes the original mandatory patient login link. |
| Staff onboarding | Admin creates staff. Reception can look up existing patients and book visits. Keep creation of new walk-ins admin-only until clinic approval. A user has one operational role in v1. |
| Scheduling | Use recurring weekly windows, breaks between windows and dated closures. Derive slots on demand. Default clinic zone is Asia/Kolkata. Protect a doctor's full time interval. Patient overlap across different doctors remains a warning unless the clinic requests a hard block. |
| Cancellation | Keep Cancelled visible in history. Soft deletion is a separate admin action. Apply the two-hour cutoff to cancellation. Propose the same cutoff for rescheduling to avoid bypassing it. |
| Files | Store metadata and an opaque storage key in PostgreSQL. Start with private storage outside the web root as specified. The storage interface allows a later move to private object storage. |
| Scope | No payments, insurance, telemedicine, AI, multi-clinic tenancy or reminders in the first migration. FR10 remains optional. No Docker work in this phase. |

## 2. Relationship map

Each box is a logical table. The diagram omits Identity's auxiliary tables, audit actor references and deletion columns for clarity. A circle indicates an optional relationship, a bar means one and a fork means many.

```mermaid
erDiagram
    USERS ||--o| USER_ROLES : assigned
    ROLES ||--o{ USER_ROLES : grants
    USERS ||--o{ REFRESH_TOKENS : holds
    USERS ||--o| DOCTORS : identifies
    USERS |o--o| PATIENTS : links
    SPECIALIZATIONS ||--o{ DOCTORS : groups
    DOCTORS ||--o{ WORK_WINDOWS : schedules
    DOCTORS ||--o{ TIME_OFF : blocks
    DOCTORS ||--o{ APPOINTMENTS : treats
    PATIENTS ||--o{ APPOINTMENTS : attends
    APPOINTMENTS ||--|{ APPOINTMENT_EVENTS : tracks
    APPOINTMENTS ||--o| MEDICAL_RECORDS : documents
    APPOINTMENTS ||--o{ PRESCRIPTIONS : attaches
    USERS |o--o{ AUDIT_EVENTS : acts
```

For example, one visit with two prescription files creates one appointment, an initial booking event, up to one medical record and two prescription rows. Doctor and patient IDs are derived from the appointment for both file and record access. Changing a doctor's name does not require editing those rows.

## 3. Physical design conventions

- Use lowercase snake_case identifiers and explicit schema names. Use UUID primary keys for business rows. Each `*_id` pointing to another table is a required UUID foreign key unless marked optional. Every unmarked column is required. Technical exceptions are identified below.
- Use `timestamptz` for instants and UTC in .NET. Store weekly clock values as `time without time zone`. Keep the clinic zone in configuration. Convert local work dates to instants before comparing appointments. PostgreSQL retains the instant, so the server must supply the clinic zone for display. [PostgreSQL date/time types](https://www.postgresql.org/docs/18/datatype-datetime.html)
- Use exact `numeric(12,2)` for the nonnegative consultation fee in INR, `date` for birth date, integers for sizes and minutes, text for contact identifiers and checked strings for statuses. Reject blank required names and codes. Store phone numbers in canonical international form, accepting the documented Indian input. A family may share a phone.
- Business rows share `id`, `created_at`, `updated_at`, `created_by`, `updated_by`, `is_deleted` default false, nullable `deleted_at` and `deleted_by`. Actor IDs reference users, with a documented system exception for bootstrap. Require both deletion fields exactly when deleted. Restore clears both and records the actor in the audit trail. Apply the same lifecycle to Identity users. Identity support rows, token rows and append-only history have their own lifecycle.
- Use restrictive foreign keys for business relationships. No cascading physical removal of visits, accounts, files or records. Archive through the service. Foreign keys ensure existence, while the service also checks that linked rows are usable. Use EF query filters for archived rows and narrowly scoped admin restore queries. [PostgreSQL constraints](https://www.postgresql.org/docs/18/ddl-constraints.html) · [EF Core query filters](https://learn.microsoft.com/en-us/ef/core/querying/filters)

## 4. Table and column dictionary

### Accounts and sessions · FR1, FR2

| Table | Columns and constraints |
|---|---|
| `auth.users` | Identity user with UUID id, full_name, email, normalized_email, phone_number and provider-managed credential, verification, security stamp and lockout fields. Require a unique normalized email even for archived users. Use email as login. Keep Identity's normalized username constraint. |
| `auth.roles` | UUID id and unique normalized role name. Seed Admin, Doctor, Receptionist and Patient. |
| `auth.user_roles` | Identity composite key (user_id, role_id). Add unique user_id for one role. Account provisioning assigns a role in the same transaction. Reject sign-in without an active role. |
| `auth.refresh_tokens` | id, user_id, family_id (opaque UUID), token_hash (unique bytea), issued_at, expires_at, optional revoked_at and optional replaced_by_id referencing this table. Require expiry after issue. Only revoked rows may point to a successor. Keep successors in the same family and account. |
| Identity support | Use the framework's configured user claims, role claims, external login, user token and any version-specific auxiliary mappings. Inspect the generated migration before naming or counting these tables. Do not implement a second password table. |

Use Identity's supported password hashing and password reset providers. Register the account, Patient role and patient link atomically. Verify normalized email uniqueness in the database, including concurrent requests. Lock out after five failed attempts. Proposed token lifetimes are 15 minutes for access and seven days for refresh. Rotate refresh tokens inside a transaction that locks the presented row. Only one exchange can succeed. Revoke the family on detected reuse and revoke sessions on password reset, account disablement or role change. Check session invalidation on protected requests. Persist and protect Identity's data protection keys outside source control. No plaintext password, reset link or raw refresh token in business tables, logs or audit events. Never migrate browser demo accounts.

[Microsoft Identity model](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/customize-identity-model?view=aspnetcore-10.0) · [Account flow](Auth.md)

### Directory and availability · FR3, FR4

| Table | Columns and constraints |
|---|---|
| `clinic.specializations` | name text, unique normalized name using a unique expression index on lower(trim(name)). Reserve archived names and restore instead of duplicating. |
| `clinic.doctors` | user_id unique, specialization_id, license_no text with unique normalized index, fee numeric(12,2) ≥ 0. One primary specialty per doctor. Doctor name and login contact live on the account. |
| `clinic.patients` | Optional unique user_id, optional walk_in_name, walk_in_phone, date_of_birth, gender, blood_group, allergies, emergency_contact_name and emergency_contact_phone. Require a nonblank walk-in name when unlinked. Once linked, use account name and phone and clear walk-in fields. Treat allergies as a single clinical narrative in v1. Exclude medical columns from reception queries. |
| `clinic.work_windows` | doctor_id, iso_weekday smallint 1–7, opens_at and closes_at local time, slot_minutes positive integer. Require opens_at before closes_at, whole-minute boundaries and at least one complete slot. Split overnight shifts at midnight. Block overlapping live windows for a doctor and weekday. |
| `clinic.time_off` | doctor_id, starts_at and ends_at instants, ends_at greater than starts_at. A closure may span multiple days. No personal reason required. |

Windows replace the single WorkStart, WorkEnd and SlotMinutes fields on Doctor. Derive complete slots from the current window start. Skip any partial final slot. Subtract time off and occupied visits. Keep the original start and end on each existing appointment even after hours change. Reject schedule changes that would invalidate future bookings until those visits are resolved. For weekly overlap use a GiST exclusion keyed by doctor, weekday and a half-open integer range of minutes since midnight over non-deleted windows.

### Visits and clinical data · FR4–FR9

| Table | Columns and constraints |
|---|---|
| `clinic.appointments` | doctor_id, patient_id, starts_at, ends_at, status text default Pending, optional reason varchar(500), optional cancelled_at and cancelled_by. Require a positive interval and finite instants. Both cancellation fields are present exactly when Cancelled. Doctor and patient links are immutable after creation. |
| `clinic.appointment_events` | id, appointment_id, actor_id referencing users, occurred_at, event_type, status_after, starts_at_after, ends_at_after, sequence_no positive integer. Unique (appointment_id, sequence_no). Append a snapshot for booking, reschedule, status change, archive and restore. No notes or reasons here. |
| `clinical.medical_records` | appointment_id unique, diagnosis and notes as optional text with at least one nonblank. Created and updated by the assigned treating doctor. Keep the same row for edits. Review signed-record amendment and retention needs before real patient use. |
| `clinical.prescriptions` | appointment_id, original_name, storage_key unique, content_type, size_bytes integer, storage_state. Use created_by and created_at for uploader and upload time. Require 1–5,242,880 bytes, PDF/JPEG/PNG MIME types and a generated key independent of the original name. Permit multiple attachments per visit. |
| `audit.audit_events` | id, occurred_at, optional actor_id referencing users, action, target_type, target_id (opaque UUID), correlation_id and outcome. Polymorphic target_id is deliberately not a foreign key. Restrict action, target type and outcome to known values. No medical content, email, credentials, raw filenames, request bodies or arbitrary JSON snapshots. |

Treat appointment history and access metadata as sensitive. Keep access to audit rows separate from ordinary application queries. The application may insert audit and history events but cannot update or delete them. Use a dedicated read-only audit path for authorized administrators. Define retention with the clinic before production.

## 5. Booking integrity and concurrency

Keep the original filtered uniqueness on (doctor_id, starts_at) for non-deleted rows whose status is not Cancelled. Add the stronger overlap constraint below so differently timed visits cannot overlap. If profiling later shows the unique index is redundant, document that change before removing it. Name both constraints so only these specific violations map to “slot unavailable.”

**Illustrative migration fragment only.** Install `btree_gist` once through a privileged migration. The final SQL belongs in an EF migration after model review.

```sql
EXCLUDE USING gist (
  doctor_id WITH =,
  tstzrange(starts_at, ends_at, '[)') WITH &&
) WHERE (NOT is_deleted AND status <> 'Cancelled')
```

The start is included and the end is excluded. For a 10:00–10:30 visit, 10:15–10:45 conflicts and 10:30–11:00 works. Completed and NoShow rows retain their historical intervals. [PostgreSQL range exclusions](https://www.postgresql.org/docs/18/rangetypes.html) · [UUID support](https://www.postgresql.org/docs/18/btree-gist.html) · [Neon extensions](https://neon.com/docs/extensions/pg-extensions)

**Transaction order for every booking, schedule edit, cancellation, reschedule and restore**

1. Authorize the actor and derive the patient's identity for self-service. Start a transaction. Lock the doctor row first, then the affected patient and existing appointment as needed. Reload protected state after locking. Directory archival follows the same ordering for affected rows and rechecks dependencies. Lock multiple rows of the same kind in sorted ID order.
2. Check active profiles, clinic date, future start, exact slot alignment and time off. Derive the end from the window on the server. Recheck these at write time even if cached slots were shown. Cross-table and time-dependent rules belong here. A permanent CHECK comparing a visit to the current clock would become false as time passes.
3. Insert or update the appointment, append the next event and record the audit action in one transaction. A failed reschedule rolls back the complete change, leaving the original time reserved. Invalidate public availability cache only after commit.
4. Map the named slot exclusion violation (23P01) and unique conflict (23505) to HTTP 409. For stale edits use Npgsql's `xmin` concurrency mapping as the original RowVersion equivalent. Compare the client-supplied version before saving and guard the update in EF. Return a conflict with reload instructions. Never silently overwrite another user's change. Use bounded retries for whole transactions on deadlocks or serialization failures, with no external side effects before commit.

[PostgreSQL locks](https://www.postgresql.org/docs/18/explicit-locking.html) · [Error codes](https://www.postgresql.org/docs/18/errcodes-appendix.html) · [Npgsql concurrency](https://www.npgsql.org/efcore/modeling/concurrency.html)

**Status rules.** A database CHECK restricts the vocabulary. The application validates the previous state and actor on each transition. If additional writers are introduced, require a shared transition routine or trigger before granting write access.

| Current | Allowed next status |
|---|---|
| Pending | Confirmed, Cancelled |
| Confirmed | Completed, NoShow, Cancelled |
| Completed, NoShow, Cancelled | None |

Only Pending and Confirmed visits can move. Preserve status on reschedule. Allow cancellation at exactly two hours before the start and reject anything closer. A cancelled appointment cannot be revived by restoring deleted data. Do not archive active appointments to bypass cancellation. Restore archived rows only after checking active parents, uniqueness and conflicts. Never cascade archive a clinical history when deactivating an account.

## 6. Data access and files

| Role | Visible data and permitted changes |
|---|---|
| Patient | Own appointments, own records and files. Book, reschedule and cancel own eligible visits. Attach and download own prescriptions. |
| Doctor | Assigned visits only. Update their status, write diagnosis and notes, and attach or retrieve prescriptions for those visits. |
| Receptionist | Clinic schedule, minimal patient lookup and booking management. Exclude clinical notes, reason, allergies, prescription metadata and file bytes. |
| Admin | Directory management, sanitized audit views and restore. Follow DESIGN's broader booking, status and prescription permissions only after explicit API policy approval. No routine access to clinical notes. |

Use server policies and ownership-scoped queries for list, detail, download and update. Enforce membership with joins to appointment and profile IDs. A UUID supplied by the browser is never proof of authorization. Public endpoints expose only approved directory fields. No patient-specific clinical data in Redis, logs, browser persistence or URL queries.

Use separate database identities for migrations, runtime and restricted audit reads. Runtime must not own tables or have schema creation, business DELETE, TRUNCATE or unrestricted audit read privileges. Grant only the specific Identity management permissions needed. Revoke unneeded public schema creation rights. Do not assume a shared connection role identifies a patient. If row-level policies are added, verify transaction-local identity and isolation under pooling. [PostgreSQL privileges](https://www.postgresql.org/docs/18/ddl-priv.html)

For files, validate extension, MIME, signature and size in the API. Authorize the visit before allocating storage. Track Staged, Ready or Failed. Write to a private generated key, verify the object, then mark Ready. Download only Ready, non-deleted files after fresh authorization. Reconcile failed or orphaned uploads separately. Soft deletion hides the file. Restore requires that the object still exists. Include private objects in backup and recovery tests alongside database metadata.

## 7. Query and index plan

| Access pattern | Candidate index beyond primary and unique keys |
|---|---|
| Patient history | appointments (patient_id, starts_at DESC, id DESC) |
| Doctor day view | appointments (doctor_id, starts_at, id) |
| Reception calendar | appointments (starts_at, id), add (status, starts_at, id) only if measured |
| Directory | doctors (specialization_id, id), work_windows (doctor_id, iso_weekday, opens_at), time_off (doctor_id, starts_at) |
| Attachments and notes | prescriptions (appointment_id, created_at DESC, id), unique medical_records (appointment_id) already covers lookup |
| Sessions and audit | refresh_tokens (user_id, family_id), audit_events (occurred_at DESC, id DESC) and (target_type, target_id, occurred_at) |
| Restore | Per-table deleted_at and id restricted to deleted rows where justified |

Use live-row partial indexes for ordinary views where the query includes the same predicate. Review all foreign key lookups and avoid duplicate indexes. Test with realistic volumes and inspect execution plans. Sort by explicit allowlisted keys with id as tie-breaker, page size 1–50, default 10. Use read-only projections, AsNoTracking and bounded query counts. Target the PDR's p95 budgets of 300 ms for cached reads and 800 ms for writes, measured end to end. [Partial indexes](https://www.postgresql.org/docs/18/indexes-partial.html)

## 8. Implementation sequence

1. Review the decisions above and approve the access matrix, recovery requirements and storage provider. Resolve the conflict between the admin role matrix and the narrower endpoint list before enabling any additional permissions.
2. Configure the .NET projects and create ordered EF migrations for Identity and sessions, directory and hours, appointments and history, clinical records and files, and audit permissions. Include the extension before exclusion constraints. Inspect generated SQL, dependency order, Identity schema and permissions. Use a reviewed deployment script and a recovery plan per change. [EF Core migration deployment](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying)
3. Only after approval, provision the Neon development environment on PostgreSQL 18. Verify extension availability and role grants. Keep connection strings backend-only in secret storage, use verified TLS, a direct connection for schema work and a pooled endpoint for API traffic. Never commit credentials or expose them through Vite. [Neon connections](https://neon.com/docs/connect/connection-pooling)
4. Seed the four roles once. Provision the initial admin through a controlled secret-backed bootstrap. Only in development, seed five specialties, three doctors, five patients and relative-date visits. Use stable identifiers for repeat runs. Keep production isolated. Use schema-only branches and synthetic fixtures for tests. [Neon branching](https://neon.com/docs/manage/branches)
5. Run [acceptance checks](DatabaseChecks.md) on disposable PostgreSQL 18 before live use. Document recovery targets and rehearse database and file restores. Obtain clinic review of privacy, access, retention and data location before using any real patient data.
