# Clinic.Infrastructure

Planned responsibilities. These files will be implemented during backend development.

| Folder | Planned files and responsibility |
|---|---|
| `Persistence/` | AppDbContext.cs connects EF Core to PostgreSQL and applies global filters. |
| `Persistence/Configurations/` | AppointmentConfiguration.cs defines relationships, concurrency checks and the unique active-slot index. |
| `Persistence/Interceptors/` | AuditInterceptor.cs stamps changes and converts deletes to soft deletes. |
| `Persistence/Migrations/` | EF Core generates database schema changes and a model snapshot here. |
| `Persistence/Seeding/` | DbSeeder.cs creates roles and development fixtures without duplication. |
| `Identity/` | ApplicationUser.cs, IdentityService.cs and RefreshToken.cs support Identity accounts, lockout, recovery and rotating sessions. |
| `Authentication/` | JwtTokenService.cs issues access tokens using protected configuration. |
| `Email/` | EmailSender.cs delivers password reset links through the configured provider. |
| `Caching/` | RedisCacheService.cs caches public directory data only. |
| `Storage/` | LocalFileStorage.cs stores prescription files outside the web root. |
