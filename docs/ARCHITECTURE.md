# ARCHITECTURE

## 1. Style
Clean (Onion) Architecture, modular monolith. Dependencies point inward.

```
Clinic.sln
├── src/
│   ├── Clinic.Domain/          # Entities, enums, interfaces (no deps)
│   ├── Clinic.Application/     # Services, DTOs, validators, interfaces, mapping
│   ├── Clinic.Infrastructure/  # EF Core, Identity, Redis, file storage, seeding
│   └── Clinic.Api/             # Controllers, middleware, DI, Program.cs
├── tests/
│   ├── Clinic.UnitTests/
│   └── Clinic.IntegrationTests/
├── docker/ (Dockerfile, docker-compose.yml)
└── docs/
```

## 2. System Diagram
```
Client (Web/Mobile/Swagger)
        │ HTTPS
        ▼
 ┌─────────────── Clinic.Api ────────────────┐
 │ Middleware pipeline:                       │
 │ Exception → CorrelationId → Serilog →      │
 │ CORS → RateLimiter → AuthN → AuthZ →       │
 │ Sunset headers → Controllers               │
 └───────┬───────────────┬───────────┬────────┘
         ▼               ▼           ▼
   Application      Redis cache   File storage
    Services                      (disk → S3)
         ▼
   EF Core DbContext ──► PostgreSQL
```

## 3. Layer Responsibilities
- **Domain:** Entity, BaseEntity (Id, audit, soft delete), enums (Role, AppointmentStatus).
- **Application:** `IAppointmentService`, `IPrescriptionService`, `IAuthService`, `ICacheService`, `IFileStorage`; DTOs; FluentValidation; Result pattern.
- **Infrastructure:** `AppDbContext`, configurations, interceptors (audit, soft delete), repositories/UoW (optional), `LocalFileStorage`, `RedisCacheService`, `DbSeeder`, `JwtTokenService`.
- **Api:** thin controllers, versioned routes, filters, ProblemDetails.

## 4. Request Flow (Book Appointment)
1. JWT validated, role checked, rate limit passed.
2. DTO validated by FluentValidation.
3. Service checks doctor availability and slot rules.
4. Insert inside transaction; unique index + RowVersion guard races.
5. Invalidate related cache keys; log event; return 201 + Location.

## 5. Cross-Cutting Concerns
| Concern | Implementation |
|---|---|
| AuthN | JWT Bearer, refresh tokens in DB (hashed) |
| AuthZ | Roles + policies + resource ownership handlers |
| Errors | Global middleware → RFC 7807 |
| Logging | Serilog + correlation ID |
| Caching | Redis cache-aside, TTL, invalidation |
| Rate limit | ASP.NET RateLimiter policies (Redis if multi-instance) |
| Versioning | Asp.Versioning, URL segment, Sunset/Deprecation headers |
| CORS | Config-driven named policy |
| Health | `/health` DB + Redis |

## 6. Deployment (Docker)
```
docker-compose
 ├── api   (ports 8080) depends_on db, redis
 ├── db    (postgres:16, volume pgdata)
 ├── redis (redis:7-alpine)
 └── seq   (optional logs UI)
```
Multi-stage Dockerfile: `sdk:8.0` build → `aspnet:8.0` runtime, non-root user, uploads volume.
Migrations applied at startup in dev; as a separate step in production.

## 7. Security Architecture
HTTPS/HSTS, security headers, secrets via env/User Secrets, parameterized queries (EF), file type verification, IDOR checks, lockout, short JWT (15 min) + refresh (7 days, rotating).

## 8. Scalability Path
Stateless API → horizontal scale; Redis for shared cache/limits; swap `IFileStorage` to S3/Azure Blob; extract Notifications as a worker/microservice; add `ClinicId` for multi-tenancy.

## 9. Architecture Decisions
| # | Decision | Reason |
|---|---|---|
| ADR-1 | Modular monolith | Simple, enough for v1 |
| ADR-2 | PostgreSQL | Free, robust |
| ADR-3 | Cache-aside Redis | Simple invalidation |
| ADR-4 | Files on disk behind interface | Easy upgrade |
| ADR-5 | URL versioning | Clear and visible |
