# Run CARS on Windows

The API uses .NET 10, ASP.NET Core Identity, EF Core, Npgsql and parameterized Dapper queries. You need Node 22, the .NET 10 SDK, and the PostgreSQL 18 bin directory on PATH. Run commands from the repository root in PowerShell. Visual Studio is optional.

## Start the local application

1. Run `.\server\dev.ps1 run`. The first run initializes a private loopback PostgreSQL data directory under server/.local/development on port 55490. It installs the SQL schema there and seeds fictional accounts and working hours. Startup does not write to Neon.
2. In another terminal run `cd client`, `npm ci` if needed, and `npm.cmd run dev -- --host 127.0.0.1 --strictPort`. If a preview already occupies port 5173, use that preview or stop it before starting Vite.
3. Open http://127.0.0.1:5173, http://127.0.0.1:5188/swagger and http://127.0.0.1:5188/health. The browser sends /api to the API through the Vite proxy.

Use a new fictional patient account or one of the local examples. Available emails include patient1@example.test, doctor1@example.test, reception@example.test and admin@example.test. For their generated test password, run the following only in a private local terminal. Never share the output.

```powershell
'Dev!2a' + [IO.File]::ReadAllText((Resolve-Path server/.local/seed))
```

Development reset emails are written to server/.local/development-mail as .eml files. Treat them like passwords. Open a message with an email reader to use the link. They do not leave the machine. File uploads are stored under server/.local/development-files. These paths, secrets and the database directory are ignored by Git.

Stop the API with Ctrl+C and shut down its database with `.\server\dev.ps1 stop-dev`. No reset or deletion is needed between runs.

## Verification

- `.\server\dev.ps1 test` runs unit and HTTP integration suites against a separate loopback test cluster on port 55489. Tests add synthetic fixtures. `.\server\dev.ps1 stop` stops only that test cluster.
- To collect coverage, run `. .\server\dev.ps1 start` from the root, then `dotnet test Clinic.slnx --no-restore -m:1 --collect:"XPlat Code Coverage" --settings coverage.runsettings --results-directory .local/reports` from the server directory. Generated migration code is excluded.
- Frontend checks in client are `npm.cmd test` and `npm.cmd run build`. To verify the live workflow with Edge, start both services, open a fresh terminal at the root, run `. .\server\dev.ps1 web-env`, then `Set-Location ../client` and `node tests/browser/live-check.mjs`. This creates a synthetic patient, appointment and attachment. The five-per-minute authentication limit applies.
- The older mock UI and tests/browser/check.mjs, journey.mjs and auth-check.mjs are only for `npm.cmd run dev -- --mode demo --host 127.0.0.1`. Standard builds always use the API.

## Production handoff

Never point dev.ps1 at a hosted database. For a hosted API, set ASPNETCORE_ENVIRONMENT=Production, ConnectionStrings__Default to a restricted Npgsql service login, ConnectionStrings__Audit to a separate audit reader login, Clinic__Origin to the exact HTTPS UI origin, Jwt__Key to a strong random secret, Storage__Root to a protected persistent path and Mail__Host, Mail__Port, Mail__User, Mail__Password and Mail__From for SMTP. Persist and protect the ASP.NET data protection keys. Serve the API behind HTTPS on the same site as the UI. Only use Seed__AdminEmail, Seed__Phone and Seed__Password for the initial controlled admin bootstrap. Never enable Seed__Fixtures on a hosted system. Configure ConnectionStrings__Redis for shared public directory caching. Without it, development uses memory. Point the EF migration command at the deployment identity separately. Keep all secrets outside Git and browser variables.

The baseline migration expects all 19 SQL tables to already exist. On a fresh database follow database/README.md first. For an existing provisioning like Neon, compare schema and role grants, back up and inspect the EF script before applying it. Do not replay deploy.sql. Run `dotnet tool restore` then `dotnet ef migrations script --idempotent -p src/Clinic.Infrastructure -s src/Clinic.Api -o .local/review.sql` from server with required settings. Runtime startup never auto-applies migrations. EF tracks the Identity model. Include reviewed SQL for non-Identity schema changes and PostgreSQL-specific objects.

## Release checks remaining

Test the production SMTP provider, restricted Neon roles and TLS, Redis availability, restore procedure, limits under real load and retention policy before storing real patient information. Local tests do not validate these services. File checks cover size, MIME, name and signature. They are not a malware scanner. Rate limits currently run per API process. The browser fetches successive pages into memory for its clinic views, so verify performance with the expected clinic size.