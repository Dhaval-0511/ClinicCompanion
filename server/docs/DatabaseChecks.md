# CARS database acceptance plan

**Partial SQL verification complete.** [Baseline assertions](../database/verify.sql) passed in rehearsal and deployment, including overlap, rebooking, reference data, history, file size and privilege checks. The full scenarios below remain pending. The frontend demo cannot establish database correctness. Run these against an isolated PostgreSQL 18 database with the real EF Core migrations and API. Use synthetic accounts and files. Record migration version, outcome and evidence without confidential information. See the [database blueprint](Database.md).

## Setup

Use two patients P1 and P2, two doctors D1 and D2, one receptionist and one administrator. Give both doctors a 09:00–12:00 window in Asia/Kolkata with 30-minute slots on test day T, a future working day. Provide independent connections for concurrency tests. Freeze the application clock for boundary cases. Count appointments, events and audit entries before and after each transaction.

| ID | Requirement and exercise | Pass condition |
|---|---|---|
| DB01 | Apply all migrations to an empty database, then apply the idempotent deployment script twice. | No duplicate tables, policies, indexes or grants. The runtime identity cannot alter schema. |
| DB02 | FR11. Run development seeding twice and inspect a production-mode seed. | Stable counts of four roles, five specialties, three doctors and five patients in development. No sample people or visits in production. |
| DB03 | FR1. Concurrent registration with case and whitespace variants of one email. Simulate failure between account and patient creation. | One normalized login, one assigned Patient role and one profile on success. No orphan on failure. No public staff registration. |
| DB04 | FR1. Lock out after five failed sign-ins, send reset for known and unknown emails, try expired and reused links, then reset successfully. | Same outward reset acknowledgement. Expired and reused tokens fail. Old password and revoked sessions fail. No password or recovery material in logs. |
| DB05 | FR1. Exchange the same refresh credential from two connections. Retry the old credential after rotation. | At most one exchange succeeds. Reuse detection invalidates the family. No raw token stored. |
| DB06 | FR2, FR3. Link a patient twice, assign an incompatible profile, duplicate a normalized license, supply a negative fee or remove an in-use specialty. | Invalid operations are rejected at the specified service or constraint layer. A shared family phone does not merge people. |
| DB07 | FR4. Submit a past slot, 09:15, 12:00, a slot crossing closing time and a slot during leave. Test the first and last complete slots. | Invalid slots fail. 09:00 and 11:30 pass if otherwise free. Adjacent windows are allowed. Overlapping windows fail. |
| DB08 | FR4. Race P1 and P2 for D1 at 10:00 using separate API clients released together. Repeat with independent transactions. | Exactly one committed appointment and booking event. The other request gets 409. D2 remains available at 10:00. |
| DB09 | FR4. Bypass slot-alignment validation in a disposable database test. Insert D1 visits 10:00–10:30 and 10:15–10:45, then try 10:30–11:00. | PostgreSQL rejects the intersecting interval with 23P01. The adjacent visit succeeds. Same-start conflicts may also hit the unique index. |
| DB10 | FR4. Race time-off creation with a booking for that interval. Race patient archival with booking. | After both transactions settle, no active visit falls in approved leave or references an archived patient. |
| DB11 | FR4. Reschedule a confirmed visit onto an occupied slot. Submit a second edit using the first client's stale version after a successful edit. | Failed move preserves original slot, status and history. The stale update cannot overwrite the successful one. |
| DB12 | FR4, FR7. Cancel at exactly two hours and again on a separate visit at one second inside the cutoff. Rebook the released slot. | Only the first cancellation succeeds. Its history remains visible. The new booking succeeds. Admin restore cannot change Cancelled into Confirmed. |
| DB13 | FR4. Try every status pair, including updates from terminal states. Inject a failure after appointment write and before event insert. | Only the transitions in the blueprint pass. The failed transaction leaves no partial appointment or history. |
| DB14 | FR2, FR5, FR6, FR9. P2, D2 and reception request P1's D1 notes and file by ID, through lists and via download. Inspect staff projections. | No disclosure through any path. P1 and D1 can retrieve the correct file. Only D1 can edit notes. Admin access follows approved policy. |
| DB15 | FR5. Upload valid PDF, JPEG and PNG fixtures at the size boundary, plus zero bytes, 5,242,881 bytes, false signatures and unsupported types. Simulate a storage failure. | Only validated Ready files can be downloaded. Failed uploads never become visible. Reconciliation detects abandoned objects. |
| DB16 | FR7. Attempt physical deletion as runtime. Archive and restore as different roles. Try restoring a conflicting visit or a file with a missing object. | Physical deletion and unauthorized restore fail. Restoration revalidates dependencies and conflicts. Archived history remains auditable. |
| DB17 | FR8. Query two pages under equal sort values, change filters and request page sizes 0, 1, 50 and 51. | Stable ordering for unchanged data, no duplicate rows across pages, maximum 50. Invalid sizes fail validation. |
| DB18 | FR9. Add a second medical record for one visit and attach two files. | The second record fails uniqueness. Both files link to the correct visit. |
| DB19 | Review grants and logs. Attempt to update audit events. Reuse a pooled connection across identities. | Runtime cannot modify history. No patient context leaks, no clinical data in caches and no credentials in logs. |
| DB20 | Restore a backup into an isolated environment and reconcile private object keys. Run representative queries with realistic synthetic volumes. | Recover records and matching files within agreed recovery targets. Document query plans, query counts and measured p95 against PDR budgets. |

Record any deviation, owner and retest outcome. Deployment requires passing release-critical checks, resolving permission ambiguities and an agreed recovery procedure. Optional reminders (FR10) are out of scope.
