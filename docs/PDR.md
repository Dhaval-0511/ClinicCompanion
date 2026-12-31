# PDR – Project Design Requirements (Product Requirements)

## 1. Project
**Name:** Clinic Appointment & Record System  **Type:** Backend REST API (+ optional frontend)  **Owner:** Dhaval Prajapati

## 2. Problem Statement
Small clinics manage bookings by phone and paper prescriptions, causing double bookings, lost records and no history for patients.

## 3. Goals
- Online appointment booking without conflicts
- Secure digital prescription/record storage
- Role-based access for admin, doctor, receptionist, patient
- Demonstrate production-grade backend skills (portfolio) and be expandable into a health startup

## 4. Non-Goals (v1)
Payments, video calls, insurance claims, mobile app, AI features.

## 5. Users & Personas
| Role | Needs |
|---|---|
| Patient | Find doctor, book/cancel, view/download prescriptions |
| Doctor | See schedule, update status, upload prescription, add notes |
| Receptionist | Book for walk-ins, reschedule |
| Admin | Manage doctors, users, restore deleted data, view logs |

## 6. Functional Requirements
| ID | Requirement | Priority |
|---|---|---|
| FR1 | Register/login with JWT + refresh | Must |
| FR2 | Role-based authorization | Must |
| FR3 | CRUD for doctors, patients, specializations | Must |
| FR4 | Book/reschedule/cancel appointment with conflict prevention | Must |
| FR5 | Upload prescription (PDF/JPG/PNG ≤5MB) | Must |
| FR6 | Authorized download of prescription | Must |
| FR7 | Soft delete + admin restore | Must |
| FR8 | Pagination, filter, sort | Must |
| FR9 | Medical record notes | Should |
| FR10 | Email/SMS reminders | Could |
| FR11 | Seed data | Must |

## 7. Non-Functional Requirements
- **Security:** HTTPS, hashed passwords, JWT, OWASP Top 10 mitigations, file validation
- **Performance:** p95 < 300 ms for reads (cached), < 800 ms writes
- **Scalability:** stateless API, Redis shared cache, storage abstraction
- **Reliability:** health checks, global error handling
- **Observability:** structured logs with correlation ID
- **Privacy:** minimum data exposure; medical data never cached or logged; consider DPDP Act 2023 (India) compliance
- **Maintainability:** clean architecture, ≥70% unit test coverage on services
- **Portability:** run with `docker compose up`

## 8. Constraints & Assumptions
.NET 8, single clinic in v1, local disk storage in v1, English only.

## 9. Success Metrics
All FRs pass integration tests; no double-booking under concurrent test; Swagger documented; one-command Docker start.

## 10. Milestones
| Week | Deliverable |
|---|---|
| 1 | Setup, DB, Identity, JWT, seeding |
| 2 | CRUD modules, validation, soft delete |
| 3 | Appointments, upload/download |
| 4 | Rate limit, caching, versioning/sunset, CORS, logging |
| 5 | Docker, tests, docs, deploy |

## 11. Risks
| Risk | Mitigation |
|---|---|
| Double booking race | Unique index + RowVersion |
| Malicious upload | Magic-byte check, size limit, no execution, random names |
| Data leak | Ownership policies, tests for IDOR |
| Scope creep | Follow Non-Goals |
