# CARS frontend

- `src/pages` contains the screens. LiveAdmin is the server-backed management page.
- `src/shared` contains reusable UI, clinic state and the API client.
- `src/features/auth` holds form validation and the optional local demo adapter.
- `tests` contains unit tests. `tests/browser` contains Playwright journeys.
- `public` contains the optimized website images. `originals` contains their source artwork.

## Connected mode

Start the API and website using the [local guide](../server/docs/LocalRun.md). In a new PowerShell terminal from the project root, run the following to test registration, booking, reception, doctor notes, file upload and patient download. The journey creates synthetic records in the local development database.

```powershell
. .\server\dev.ps1 web-env
Set-Location ../client
npm.cmd run test:live
npm.cmd run test:admin
```

## Standalone demo

Run `npm.cmd run demo` at port 5174, then `npm.cmd run test:demo` in a second client terminal. This separate mode uses fictional in-browser data. It does not verify the backend.