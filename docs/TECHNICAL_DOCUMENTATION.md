# Clinic Appointment & Record System – Technical Documentation

## 1. Overview
A REST API (ASP.NET Core 8, EF Core, Redis, Docker) for clinics to manage patients, doctors, appointment booking and prescription/medical-record file uploads. Designed so it can grow into a health-startup platform (multi-clinic, telemedicine, payments).

## 2. Tech Stack
| Layer | Choice |
|---|---|
| Framework | ASP.NET Core 8 Web API |
| ORM | EF Core 8 (Code First, Migrations) |
| Database | PostgreSQL 16 (or SQL Server) |
| Cache / rate-limit store | Redis 7 |
| Auth | ASP.NET Identity + JWT access token + refresh token |
| Validation | FluentValidation |
| Mapping | AutoMapper / Mapster |
| Logging | Serilog (Console, File, Seq optional) |
| Docs | Swagger / Swashbuckle |
| Container | Docker + docker-compose |
| Tests | xUnit, Moq, Testcontainers |

## 3. Feature List
### 3.1 Authentication & Authorization
- Register / Login / Refresh token / Logout (revoke refresh token)
- Password hashing via Identity; lockout after 5 failed attempts
- Roles: **Admin, Doctor, Receptionist, Patient**
- Role-based and policy-based authorization (e.g. `OwnsRecord`, `DoctorOfAppointment`)

### 3.2 CRUD Modules (EF Core)
| Module | Operations |
|---|---|
| Users/Patients | Create, read, update, soft-delete, list with paging/filter/sort |
| Doctors | CRUD, specialization, availability slots |
| Appointments | Book, reschedule, cancel, confirm, complete, list |
| Prescriptions | Upload, list, download, soft-delete |
| Medical Records | Notes, diagnosis, linked to appointment |
| Specializations / Clinics | CRUD (Admin) |

### 3.3 Appointment Booking Rules
- No double booking (unique index on DoctorId + StartTime, plus concurrency token `RowVersion`)
- Only future slots; within doctor working hours
- Status flow: Pending -> Confirmed -> Completed | Cancelled | NoShow
- Cancellation allowed up to 2 hours before start

### 3.4 File Upload & Download
- Multipart upload for prescriptions (PDF, JPG, PNG; max 5 MB)
- Validate extension, MIME type and magic bytes; random GUID filename; stored outside web root (`/app/uploads`) via `IFileStorage` (swap to S3/Azure Blob later)
- Download via authorized endpoint streaming `FileStreamResult`; only owner patient, treating doctor, Admin

### 3.5 Validation
- FluentValidation on all request DTOs; consistent `ProblemDetails` (RFC 7807) errors
- Model-state auto 400 responses

### 3.6 Soft Delete
- `ISoftDelete { IsDeleted, DeletedAt, DeletedBy }`; EF global query filter; SaveChanges interceptor converts Delete to update
- Admin endpoint to restore; `IgnoreQueryFilters()` for admin audit

### 3.7 Auditing
- `CreatedAt, CreatedBy, UpdatedAt, UpdatedBy` set by interceptor

### 3.8 Rate Limiting
- Built-in `Microsoft.AspNetCore.RateLimiting`: global fixed window 100 req/min per IP; auth endpoints 5/min; upload 10/min per user; returns 429 with `Retry-After`

### 3.9 API Versioning & Sunset
- `Asp.Versioning.Mvc`; URL segment `/api/v1/...`
- Deprecated versions flagged `[ApiVersion("1.0", Deprecated = true)]`
- **Sunset policy**: middleware adds `Deprecation`, `Sunset` (RFC 8594) and `Link` headers to old versions; ≥6 months notice

### 3.10 Caching
- Response caching for public lists (specializations, doctors list)
- Redis distributed cache (`IDistributedCache`) with cache-aside; keys like `doctors:list:{page}`; invalidated on write
- Short TTL (5 min); never cache patient medical data

### 3.11 CORS
- Named policy `Frontend`; allowed origins from config; specific methods/headers; no wildcard in production

### 3.12 Logging & Monitoring
- Serilog structured logs, request logging, correlation ID (`X-Correlation-ID`)
- Global exception middleware -> ProblemDetails
- Health checks `/health` (DB, Redis)
- Never log passwords, tokens or medical content

### 3.13 Seeding
- On startup (dev): roles, admin user, specializations, sample doctors/patients
- Idempotent; admin credentials from environment variables

### 3.14 Docker
- Multi-stage Dockerfile; docker-compose services: `api`, `db`, `redis`, optional `seq`, `pgadmin`
- Volumes for DB and uploads

### 3.15 Extras (Startup Expansion)
Email/SMS reminders (background service), multi-clinic tenancy, telemedicine, payments, patient mobile app, analytics.

## 4. API Endpoints (v1)
| Method | Route | Role |
|---|---|---|
| POST | /api/v1/auth/register | Public |
| POST | /api/v1/auth/login | Public |
| POST | /api/v1/auth/refresh | Public |
| POST | /api/v1/auth/logout | Authenticated |
| GET | /api/v1/doctors?specialization=&page= | Public (cached) |
| POST/PUT/DELETE | /api/v1/doctors | Admin |
| GET | /api/v1/doctors/{id}/slots?date= | Authenticated |
| POST | /api/v1/appointments | Patient, Receptionist |
| GET | /api/v1/appointments | Role-scoped |
| PUT | /api/v1/appointments/{id}/reschedule | Patient, Receptionist |
| PATCH | /api/v1/appointments/{id}/status | Doctor, Receptionist |
| DELETE | /api/v1/appointments/{id} | Cancel (soft) |
| POST | /api/v1/prescriptions (multipart) | Doctor, Patient |
| GET | /api/v1/prescriptions/{id}/download | Owner, Doctor, Admin |
| GET | /api/v1/patients/{id}/records | Owner, Doctor |
| POST | /api/v1/admin/restore/{entity}/{id} | Admin |
| GET | /health | Public |

## 5. Data Model
- **ApplicationUser** (Id, FullName, Email, Phone, DOB, Gender)
- **Doctor** (Id, UserId, SpecializationId, LicenseNo, Fee, WorkStart, WorkEnd, SlotMinutes)
- **Patient** (Id, UserId, BloodGroup, Allergies, EmergencyContact)
- **Specialization** (Id, Name)
- **Appointment** (Id, PatientId, DoctorId, StartTime, EndTime, Status, Reason, RowVersion)
- **Prescription** (Id, AppointmentId, PatientId, DoctorId, FileName, StoredName, ContentType, Size, UploadedAt)
- **MedicalRecord** (Id, AppointmentId, Diagnosis, Notes)
- **RefreshToken** (Id, UserId, Token, ExpiresAt, RevokedAt)
All business entities include audit + soft-delete fields.

## 6. Configuration (env)
`ConnectionStrings__Default`, `Redis__Connection`, `Jwt__Key/Issuer/Audience/ExpiryMinutes`, `Cors__Origins`, `Seed__AdminEmail/Password`, `Upload__MaxBytes`.

## 7. Roadmap
1. MVP: Auth, CRUD, booking, upload. 2. Hardening: rate limit, caching, logging, Docker. 3. Tests + CI. 4. Startup: multi-clinic, notifications, payments.
