# CARS frontend implementation plan

Build the complete English-language web app for a single clinic in `client/`. A patient should be able to book a visit, a receptionist should see it on the calendar, a doctor should complete the visit, and the patient should find the resulting prescription. All four roles will use the same simulated clinic before work starts in `server/`. Docker comes last.

## 1. Scope and decisions

Use PDR.md for priorities, FRONTEND_ARCHITECTURE.md for the client structure, DESIGN.md for validation and permissions, TECHNICAL_DOCUMENTATION.md for API behavior, and RULES.md and ARCHITECTURE.md for cross-cutting constraints. The sequence below replaces the backend-first milestone order for this build.

These are proposed defaults for the prototype. Keep them in one permission map and typed API contracts so differences can be resolved before connecting the server.

| Question | Frontend decision |
|---|---|
| Admin permissions differ between DESIGN and the endpoint table | Follow the DESIGN matrix in mock mode for booking, status updates and prescription uploads. Require explicit API policy support before enabling each in live mode. Admin access to prescriptions does not imply access to clinical notes. |
| Patients can only cancel in the status matrix, but a reschedule endpoint exists | Allow self-rescheduling through the dedicated operation. Patients cannot set a clinical status. Receptionists can reschedule on behalf of patients. |
| Cancellation is both a status and a soft delete in the docs | Use the documented DELETE operation, release the slot and show Cancelled in mock history. Confirm how the API returns cancelled visits. Keep cancellation separate from admin restore actions. |
| Registration and staff permissions are incomplete | Public registration creates patients only. Admin manages staff and patients. Receptionists can find patients for bookings using minimal details. Confirm permission to create new walk-in patients before enabling that action in live mode. |
| Records and file permissions | Patients read their own records. Treating doctors read records and write visit notes. Default prescription soft deletion to admin only pending a policy. Receptionists have no clinical record or file access. |
| Scheduling details | Use a configurable clinic time zone, initially Asia/Kolkata. Exchange timestamps with offsets, label displayed times and test date boundaries. Keep the cancellation cutoff separate from rescheduling until that rule is defined. |
| Refresh token transport | Prefer a rotating HttpOnly cookie and in-memory access token. DESIGN shows a refresh token in JSON. Agree on transport, session restoration and cookie protections before live login. |

Defer optional email/SMS reminders (FR10). Exclude payments, insurance, video calls, AI, native mobile apps and multi-clinic management from v1.

## 2. Build sequence

### Phase 1 — Client foundation and simulated API

- Scaffold React 18, Vite and strict TypeScript. Configure ESLint, Prettier, conventional commits, Husky when Git is initialized, Vitest, React Testing Library and Playwright. Document local setup, mock mode, demo accounts and reset steps in `client/README.md`. Provide `.env.example` without secrets.
- Follow `app → pages → features → shared`. Pages compose features. Features never import one another. Keep business logic in hooks and services, Axios in API modules and shared DTOs, enums and permissions in shared code. No `any`.
- Use React Router v6 with lazy pages, TanStack Query for non-sensitive server data, Zustand for session and UI, React Hook Form with Zod, and date-fns for display.
- Use Mock Service Worker (proposed) to intercept the same Axios requests the real API will receive under `/api/v1`. Enable mocks only in development and tests. Use one resettable in-memory dataset with four roles, five specializations, three doctors, five patients, appointments relative to today and synthetic records/files. Preserve clinic changes across sign-outs in the same tab. A page reload resets the demo.
- Model ownership, status transitions, pagination, latency, validation, conflicts and error responses in handlers. Simulate a slot being taken after selection. Keep unfinished endpoint definitions marked provisional.

**Exit check** — Run locally without a backend. A mock list loads, filters and handles simulated errors through the real client request path. Production builds exclude demo handlers.

### Phase 2 — Shared interface and navigation

- Use Tailwind, CSS variables, teal/blue accents, slate neutrals, Inter, 12–20 px radii and restrained shadows. Use accessible Radix primitives where useful. Omit optional Bootstrap initially. Support light and dark themes with clear focus and contrast.
- Create a desktop sidebar and top bar, mobile navigation, page headers, form controls, confirmation dialogs, status badges with text, appointment cards, timeline, slot buttons, responsive tables, file dropzone and feedback components. Use Lucide, react-hot-toast and reduced-motion-aware Framer Motion transitions.
- Design busy, empty, no-results, failed, retry and success states alongside each screen. Tables support search, filtering, sorting and numbered pages, default 10 and maximum 50. Keep sensitive search values out of browser URLs.
- Review the patient booking flow and staff calendar at phone, tablet and desktop widths before reusing the layout across roles.

**Exit check** — Keyboard and touch users can navigate both layouts, operate dialogs and read appointment status without relying on color.

### Phase 3 — Public pages, authentication and permissions (FR1, FR2, FR11)

- Build public doctor search by specialization, login and registration. Require login for available slots. Preserve the selected doctor through sign-in. Validate name, email, phone (E.164 or Indian mobile) and password (8+ characters with upper/lowercase, digit and symbol). Map duplicate email and lockout responses to the form.
- Implement session restoration, role-specific landing pages, guarded routes, logout and forbidden, missing-page and server-error views. Coordinate concurrent 401 responses through one refresh, retry once and sign out on failure.
- Map ProblemDetails field errors and safe trace IDs. Handle 403, 404, 409, 413, 415, 429 with Retry-After, network errors and 5xx responses. Never automatically replay a failed booking after an ambiguous network result. Let the user check their appointments first.
- Keep sensitive content in active views only. Never persist or log medical data, files, credentials or tokens. Bypass reusable caches for clinical data. Clear private state and pending requests on account changes. Cache public directories only with appropriate expiration and invalidation.

**Exit check** — Sign in as each role, open a forbidden deep link, exercise expiration and sign out. Switching accounts must leave no previous user's data visible.

### Phase 4 — Patient booking and shared appointment logic (FR4, FR8)

- Build patient dashboard, doctor details, booking, confirmation, upcoming visits, history and visit details. Show specialization, fee, hours and availability. Offer date → slot → reason (up to 500 characters) → review → submit.
- Accept only future slots aligned to the doctor's working hours and duration. Disable repeat submissions. Refresh availability on changes. On 409, preserve the form, reload slots and prompt for a new time. A failed reschedule keeps the original booking.
- Support self-rescheduling and ask for confirmation before cancellation for active visits. Allow cancellation when at least two hours remain. Show why the action is unavailable inside the cutoff.
- Share one transition model across roles. Pending can become Confirmed or Cancelled. Confirmed can become Completed, Cancelled or NoShow. Terminal visits offer no further status actions.

**Exit check** — A patient can book, recover from a conflict, reschedule and cancel. Tests cover exactly two hours, just below two hours, closed hours, occupied slots and invalid transitions.

### Phase 5 — Reception and doctor workflows (FR3, FR4, FR8, FR9)

- **Receptionist** — Open the clinic calendar with day/week and compact mobile agenda views. Filter by doctor, date and status. Find a patient, book a walk-in, reschedule, cancel, confirm, complete or mark no-show. Reuse the booking controls. Keep clinical notes and prescriptions out of this workspace.
- **Doctor** — Open today's own schedule, navigate dates, inspect assigned visits and update permitted statuses. Open the linked patient record, review history and add or update diagnosis and notes for the appointment. Warn before discarding an unsaved edit.
- Refresh related calendars, visit lists and available slots after changes. Display stale-update errors and reload the affected visit before another edit.

**Exit check** — A receptionist books a visit and the assigned doctor sees it after sign-in. Another doctor cannot open that visit by URL. The patient can read the saved record.

### Phase 6 — Prescriptions and medical history (FR5, FR6, FR9)

- Add patient prescriptions and records pages, a doctor upload action within visit details and authorized admin file actions. Support multiple files per appointment and patient uploads against their own visits.
- Validate PDF, JPG/JPEG and PNG extensions, MIME type and a maximum of 5,242,880 bytes per file. Use multipart FormData, progress, failure feedback and manual retry. File signature verification remains a server responsibility.
- Fetch authorized downloads as blobs, support preview where appropriate and revoke object URLs after use. Handle missing files, denied access, oversized uploads and unsupported formats.

**Exit check** — Upload a synthetic prescription as the treating doctor and download it as the patient. Test the size boundary, incorrect type, other patients, unrelated doctors and receptionist denial.

### Phase 7 — Administration (FR3, FR7, FR8)

- Build admin overview, users, patients, doctors, specializations, all appointments, deleted items and sanitized logs. Use working create, detail, edit and soft-delete flows for directory entities. Include roles, doctor license, specialization, fee, working hours and slot duration. Surface duplicate-license and dependency errors.
- Show the affected item before soft deletion. Provide admin-only restore with conflict handling and refresh active and deleted lists. Never offer permanent deletion. Keep clinical content, credentials and tokens out of logs.

**Exit check** — Create a specialization and doctor, verify availability in patient search, edit the doctor, soft-delete and restore the entry. Check paging and filters after every mutation.

### Phase 8 — Frontend acceptance before backend work

Write tests during every phase. Run the complete suite here.

| Check | Required evidence |
|---|---|
| Unit | Zod schemas, permissions, dates, cutoff, status transitions, file limits and error mapping. Test each client service method and target at least 70% coverage. |
| Component | Role navigation, form errors, keyboard focus, calendar, upload progress, empty lists and recovery from failed requests. |
| Browser | Four role journeys, including one continuous patient booking → reception confirmation → doctor notes, upload and completion → patient download. Test admin restore independently. |
| Quality | Type check, lint, tests and production build pass without warnings. Check mobile and desktop layouts, keyboard access, reduced motion, contrast, slow loading and session cleanup. |
| Handoff | README, route and permission map, mock API inventory, unresolved API decisions, test results and relevant architecture decisions are documented. Update project docs for approved changes. |

The frontend is complete against mocks when every required role workflow passes without a running server, all visible controls work, and remaining dependencies are documented. Mock tests cannot establish real authorization, durable storage or protection against concurrent bookings.

## 3. After frontend acceptance

1. **Backend and integration** — Implement the .NET 8 API locally. Reconcile Swagger with the client contracts, including current-user identity, on-behalf-of booking and patient ID, concurrency token, status and cancellation history, record writes, prescription lists/deletion, directory CRUD, deleted-item lists and logs. Verify permission decisions above. Switch off mocks and rerun the journeys. Test server ownership checks, simultaneous bookings, upload signatures, token rotation, rate limits, privacy and API performance against the PDR targets.
2. **Docker last** — Only after integrated acceptance, add pinned multi-stage non-root builds, nginx SPA fallback, web/API origins, PostgreSQL, Redis, persistent database and upload volumes, and health checks. Run container-dependent tests and verify a clean `docker compose up`, direct-route reloads and data persistence.
