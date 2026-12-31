# RULES (Project & Coding Rules)

## 1. Architecture Rules
1. Domain has no external dependencies; Api never touches DbContext directly.
2. Controllers are thin: validate → call service → map result.
3. No business logic in controllers or EF configurations.
4. Use interfaces + DI for all services; no static state.

## 2. Coding Standards
- C# naming: PascalCase types/methods, camelCase locals, `_field` private fields, `I` prefix interfaces.
- Async everywhere with `CancellationToken`; suffix `Async`.
- Nullable reference types enabled; warnings as errors.
- Never expose entities in API; always DTOs.
- One class per file; methods < 40 lines.
- No magic strings – use constants/options classes.

## 3. API Rules
- All routes versioned (`/api/v1`), plural nouns, lowercase.
- Correct HTTP verbs and status codes; errors via ProblemDetails.
- All list endpoints paginated (max 50).
- Deprecated version must emit Deprecation + Sunset headers and stay live ≥6 months.
- Every endpoint documented in Swagger with response types.

## 4. Security Rules
- `[Authorize]` by default; `[AllowAnonymous]` only when justified.
- Check resource ownership on every by-id access (prevent IDOR).
- Never log passwords, tokens, prescriptions or medical text.
- Secrets only in env/User Secrets; never commit `.env` or keys.
- Uploads: whitelist type, size limit, magic-byte check, GUID names, outside wwwroot.
- CORS: explicit origins only in production.
- Refresh tokens are rotated and stored hashed.

## 5. Database Rules
- Code First with migrations; one migration per change, named meaningfully.
- Never hard-delete business data; use soft delete.
- Use `AsNoTracking()` for read queries; avoid N+1 (use `Include`/projection).
- Add indexes for filtered/sorted columns; use transactions for multi-step writes.
- Seeding must be idempotent.

## 6. Caching Rules
- Cache only non-sensitive, read-heavy data with TTL.
- Invalidate on write; key format `entity:scope:id`.
- Never cache patient-specific medical data.

## 7. Git Rules
- Branches: `main`, `develop`, `feature/*`, `fix/*`.
- Conventional commits: `feat:`, `fix:`, `docs:`, `refactor:`, `test:`, `chore:`.
- PR required; build and tests must pass before merge.
- `.gitignore`: bin, obj, .env, uploads, logs.

## 8. Testing Rules
- Every service method has unit tests; every endpoint has an integration test for happy path + auth failure.
- Bug fix requires a regression test.
- Target ≥70% coverage.

## 9. Docker Rules
- Multi-stage builds; run as non-root; pin image versions.
- Config via environment variables; volumes for DB and uploads.
- `docker compose up` must start the full stack.

## 10. Documentation Rules
- Keep README, PDR, ARCHITECTURE, DESIGN, RULES updated with each major change.
- Record big decisions as ADRs.
- XML comments on public APIs.

## 11. Definition of Done
Code reviewed, tests passing, Swagger updated, no warnings, migration included, logs and errors handled, docs updated.
