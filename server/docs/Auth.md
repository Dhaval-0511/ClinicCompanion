# Account flow for later implementation

The browser currently runs a local demonstration. Replace client/src/features/auth/local.ts with an API adapter and remove Explore demo and the local inbox before using live accounts. Do not import local verifiers into Identity.

| Browser page | Proposed endpoint under /api/v1 | Server responsibility |
|---|---|---|
| /sign-up | POST /auth/register | Validate contact details, create the Identity user and patient together, enforce the patient role |
| /sign-in | POST /auth/login | Validate credentials, enforce lockout and issue a session |
| /forgot-password | POST /auth/forgot-password | Return the same acknowledgement for all addresses, rate limit and privately email an expiring link for a known user |
| /reset-password | POST /auth/reset-password | Verify the single-use token, replace the password, invalidate sessions and require a fresh login |
| Portal startup | POST /auth/refresh and GET /auth/me | Rotate the refresh token and return the current user's permitted profile |
| Sign out | POST /auth/logout | Revoke the refresh session and clear its cookie |

Use Identity for credentials and reset tokens. Keep access tokens in memory and prefer a Secure, HttpOnly refresh cookie with appropriate cross-site request protection. Enforce resource ownership on the server. Keep sensitive values out of logs. See the [OWASP recovery guide](https://cheatsheetseries.owasp.org/cheatsheets/Forgot_Password_Cheat_Sheet.html).
