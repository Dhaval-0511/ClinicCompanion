# CARS backend

| Project | Responsibility |
|---|---|
| [Clinic.Api](src/Clinic.Api/) | Program.cs starts the host. Endpoints defines HTTP routes. Setup configures middleware and development data. |
| [Clinic.Application](src/Clinic.Application/) | Request models, validation, scheduling and file rules |
| [Clinic.Domain](src/Clinic.Domain/) | Roles, cancellation cutoff and status transitions |
| [Clinic.Infrastructure](src/Clinic.Infrastructure/) | Services for clinic workflows, Identity accounts, PostgreSQL persistence and file storage |
| [Tests](tests/) | Unit tests for rules and HTTP integration tests against isolated PostgreSQL |

[Local setup](docs/LocalRun.md) · [Database design](docs/Database.md) · [SQL scripts](database/README.md) · [Test scenarios](docs/DatabaseChecks.md)

Run `.\verify.ps1` here to check every documented HTTP method and route. It records only successful route templates under .local/reports. Run `.\dev.ps1 stop` to stop the test cluster after verification.