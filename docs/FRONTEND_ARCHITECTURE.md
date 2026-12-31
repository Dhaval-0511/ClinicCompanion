# FRONTEND ARCHITECTURE – Clinic Appointment & Record System

## 1. Stack
| Purpose | Choice |
|---|---|
| Build | React 18 + Vite + TypeScript |
| Styling | Tailwind CSS (layout/utilities) + custom CSS layer (premium effects) + Bootstrap (optional, scoped) |
| Routing | React Router v6 |
| Server state | TanStack Query (caching, retries) |
| Client state | Zustand (auth, UI) |
| Forms | React Hook Form + Zod |
| HTTP | Axios with interceptors (JWT, refresh, 401/429 handling) |
| Animation | Framer Motion |
| Icons / Toast | Lucide, react-hot-toast |
| Dates | date-fns |
| Tests | Vitest, React Testing Library, Playwright |

## 2. Tailwind + Bootstrap: How to combine safely
Both define overlapping classes (`.container`, `.collapse`, `.hidden`-like utilities, `.row`, `.btn`, reset styles), so loading both raw causes conflicts.
Rules:
1. **Tailwind = primary.** Use it for layout, spacing, typography, responsive design.
2. **Bootstrap = components only** (Modal, Dropdown, Offcanvas, Tooltip, Carousel via `react-bootstrap`). Import only needed SCSS parts, never the full grid/utilities.
3. Put Bootstrap inside a cascade layer, loaded before Tailwind:
```css
/* src/styles/index.css */
@layer bootstrap, base, components, utilities;
@import "bootstrap/dist/css/bootstrap.min.css" layer(bootstrap);
@tailwind base; @tailwind components; @tailwind utilities;
```
4. Or set Tailwind `prefix: 'tw-'` if you want zero collisions.
5. Never use Bootstrap grid (`row/col-*`) – use Tailwind grid/flex.
6. Simpler alternative: Tailwind + shadcn/ui (Radix) gives Bootstrap-style components without a second CSS framework.

## 3. Where Tailwind "lacks" and how to get a premium look
Tailwind can do most of it with arbitrary values and plugins; the rest goes in custom CSS (`src/styles/effects.css`).
| Effect | How |
|---|---|
| Realistic layered shadows | Custom `boxShadow` tokens with 3–5 stacked shadows in `tailwind.config` |
| Glassmorphism | `backdrop-blur-xl bg-white/10 border border-white/20` + inner highlight in CSS |
| Gradient borders / glow | CSS `mask` / `conic-gradient` class `.gradient-border` |
| Mesh / aurora backgrounds | Custom CSS radial-gradient layers, animated with keyframes |
| Noise/grain texture | SVG noise overlay pseudo-element |
| 3D tilt, spring, page transitions | Framer Motion |
| Skeleton shimmer | Keyframes in config |
| Neumorphism / soft UI | Custom shadow tokens |
| Smooth scroll, reveal | Framer Motion `whileInView` or Lenis |
| Dark mode | Tailwind `darkMode: 'class'` + CSS variables |
Use CSS variables for the design tokens (colors, radius, shadows) so Tailwind and custom CSS share one source.

## 4. Architecture: Feature-Sliced (feature-based)
```
Layers: app → pages → features → shared (imports only go downward)
```
```
clinic-frontend/
├── public/
├── src/
│   ├── app/
│   │   ├── App.tsx
│   │   ├── router.tsx              # routes + lazy loading
│   │   ├── providers.tsx           # QueryClient, Theme, Toaster
│   │   └── guards/
│   │       ├── ProtectedRoute.tsx
│   │       └── RoleRoute.tsx
│   ├── pages/
│   │   ├── auth/ (LoginPage, RegisterPage)
│   │   ├── patient/ (Dashboard, BookAppointment, MyAppointments, Prescriptions)
│   │   ├── doctor/ (Schedule, PatientRecords, UploadPrescription)
│   │   ├── receptionist/ (Calendar, WalkInBooking)
│   │   ├── admin/ (Doctors, Users, DeletedItems, Logs)
│   │   └── errors/ (NotFound, Forbidden, ServerError)
│   ├── features/
│   │   ├── auth/        { api, hooks, store, components, schemas, types }
│   │   ├── appointments/ { api, hooks, components (SlotPicker, AppointmentCard), schemas, types }
│   │   ├── doctors/
│   │   ├── prescriptions/ { api, hooks, components (FileDropzone, PrescriptionViewer) }
│   │   ├── patients/
│   │   └── admin/
│   ├── shared/
│   │   ├── api/ (axiosClient.ts, interceptors.ts, endpoints.ts)
│   │   ├── components/
│   │   │   ├── ui/        # Button, Input, Modal, Card, Badge, Table, Skeleton
│   │   │   ├── layout/    # AppShell, Sidebar, Topbar, PageHeader
│   │   │   └── feedback/  # EmptyState, ErrorBoundary, Loader
│   │   ├── hooks/ (useDebounce, useMediaQuery, useDownload)
│   │   ├── lib/ (utils.ts, formatDate.ts, cn.ts, constants.ts)
│   │   ├── types/ (api.ts, enums.ts)
│   │   └── config/ (env.ts, roles.ts)
│   ├── styles/
│   │   ├── index.css               # layers + tailwind directives
│   │   ├── tokens.css              # CSS variables (colors, shadows, radius)
│   │   ├── effects.css             # glass, glow, gradient-border, noise
│   │   └── bootstrap-overrides.scss
│   ├── assets/ (images, fonts, svg)
│   ├── main.tsx
│   └── vite-env.d.ts
├── tests/ (unit, e2e)
├── .env.example                    # VITE_API_URL=http://localhost:8080/api/v1
├── tailwind.config.ts
├── postcss.config.js
├── vite.config.ts
├── tsconfig.json
├── Dockerfile                      # node build → nginx
├── nginx.conf
└── package.json
```

## 5. Key Design Decisions
- **API layer:** each feature has `api.ts` (Axios calls) and `hooks.ts` (TanStack Query). Components never call Axios directly.
- **Auth:** access token in memory, refresh token in httpOnly cookie if backend allows (else secure storage); interceptor refreshes on 401 once and retries; logout on refresh failure.
- **Route guards:** `RoleRoute allowed={['Doctor']}` matches backend roles (Admin, Doctor, Receptionist, Patient). UI hiding is cosmetic; backend enforces.
- **Errors:** parse backend ProblemDetails into field errors for React Hook Form; 429 shows retry-after toast; 409 shows "slot already taken".
- **Files:** upload with FormData + progress (Axios `onUploadProgress`); download via blob and `URL.createObjectURL`; client-side checks for type and 5 MB limit mirror backend.
- **Performance:** route-level `React.lazy`, image optimization, memoized lists, query caching (staleTime 60s), skeletons for loading.
- **Accessibility:** Radix/React-Bootstrap primitives, focus rings, ARIA, reduced-motion respect for animations.
- **Responsive:** mobile-first; sidebar collapses to bottom nav/offcanvas.

## 6. UI Design System
- Tokens: primary (teal/blue medical), neutral slate, success/warn/danger; radius 12–20px; font Inter/Plus Jakarta Sans.
- Components: Card (glass variant), Button (primary/ghost/glow), Stat tile, Appointment timeline, Slot chips, Dropzone, Data table with filters.
- Motion: 150–300 ms ease-out, spring for modals, stagger for lists.

## 7. Rules
1. Tailwind first; custom CSS only for effects Tailwind can't express cleanly.
2. Bootstrap JS components via react-bootstrap only; no jQuery, no Bootstrap grid.
3. No business logic in components – put it in hooks/services.
4. Type everything; no `any`.
5. Features don't import from each other; share via `shared/`.
6. Validate with Zod mirroring backend rules.
7. Never store medical data in localStorage.
8. Conventional commits, ESLint + Prettier + Husky.

## 8. Docker
`docker-compose` adds `web` (nginx serving Vite build on :3000) next to `api`, `db`, `redis`; nginx handles SPA fallback to `index.html`. Backend CORS must allow the web origin.
