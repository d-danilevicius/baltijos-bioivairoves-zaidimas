# Implementation Plan: Production readiness

**Feature:** `specs/026-production-readiness/spec.md`
**Branch:** `026-production-readiness`
**Status:** draft
**Depends on features:** 001-registration, 002-login, 003-access-control, 008-join-class, 023-openapi-documentation

## Summary

The server gets the protections that a public server needs: Identity lockout, separate request limits for login, registration and class join, trusted forwarded headers, a checked Data Protection key folder, session times (15 minutes of inactivity, 2 hours absolute), the standard Identity security stamp validation restored and running together with the absolute check, the security stamp update at the logout, one audit entry for `403`, the `401` body, two health checks, four API response headers and a strict production configuration. The outside answer of a failed login is always the same `401`; the real reason goes to the action log. Docker, Caddy and the server belong to the next feature. The existing CSRF protection, the HTTPS redirection and HSTS stay as they are.

## Technical Context

- **Language and version:** C# with .NET 10 (server); TypeScript (frontend).
- **Libraries:** as selected in `docs/architecture.md` (section 1). No new library and no new NuGet or npm package: Identity lockout and security stamp, `Microsoft.AspNetCore.RateLimiting`, `ForwardedHeadersMiddleware` and Data Protection are part of ASP.NET Core.
- **Frontend:** React with Vite and React Router; existing pages and helpers.
- **Storage:** PostgreSQL through Entity Framework Core; no schema change and no migration (the lockout columns and `SecurityStamp` exist in the Identity tables; the action log gets two new action names).
- **Testing:** xUnit (unit and integration, PostgreSQL in Testcontainers), Vitest and React Testing Library.
- **Target platform:** the server behind one reverse proxy (Caddy) in a Docker network; current browsers.
- **Constraints:** HTTPS only; CSRF unchanged (login and registration stay exempt as before); secrets are not stored in the repository; classes stay below 200 lines.

## Structure and Main Components

- Server (new folder `Security/` for the small classes of this feature):
  - `Security/LockoutSettings.cs, RateLimitSettings.cs, SessionSettings.cs, ForwardedProxySettings.cs, DataProtectionSettings.cs` – the settings read from the configuration, with the defaults of VT-002: `RateLimitSettings` (`LoginPerMinute` 120, `JoinClassPerMinute` 60, `RegisterPerMinute` 60), `SessionSettings` (`AbsoluteHours` 2, `InactivityMinutes` 15, `SecurityStampMinutes` 5), `LockoutSettings` (`MaxFailedAttempts` 5, `Minutes` 15), `ForwardedProxySettings` (`KnownProxies`, `KnownNetworks`), `DataProtectionSettings` (`KeysPath`).
  - `Security/SecuritySettingsValidation.cs` – the ranges of VT-002 as data annotations (`[Range]`) on the settings classes, and `SessionSettingsValidator` (`IValidateOptions<SessionSettings>`) for the rules between values (inactivity not longer than the absolute time; security stamp interval shorter than half of the inactivity time); the settings are registered with `ValidateDataAnnotations` and `ValidateOnStart`, so a wrong value stops the start in every environment.
  - `Security/RateLimitPolicyName.cs` – the three policy names.
  - `Security/RateLimitExtensions.cs` – `AddRequestLimits`: one fixed-window policy per endpoint, partitioned by the client address (`unknown` when there is none); a rejected request gets `429` with `Retry-After` and the ProblemDetails error code `TooManyRequests`.
  - `Security/ForwardedHeadersExtensions.cs` – `AddProxyHeaders` and `UseProxyHeaders`: `X-Forwarded-For` and `X-Forwarded-Proto` from the listed proxies and networks only; with both lists empty the middleware is not added; an entry that is not an address (proxies) or an address with a prefix length (networks) stops the start with a message that names the setting.
  - `Security/DataProtectionExtensions.cs` – fixed application name and `PersistKeysToFileSystem` with the configured folder.
  - `Security/ProductionConfigurationCheck.cs` – in the production environment stops the start when `DataProtection:KeysPath` is empty, cannot be created or a test file cannot be written and deleted in it, or when `AllowedHosts` is empty or any entry contains `*`; the message names the setting, not its value.
  - `Security/SessionStartProperty.cs` – the name of the authentication property that holds the session start time.
  - `Security/AbsoluteSessionValidator.cs` – checks the start time against `TimeProvider`; rejects the principal and signs out when the time is missing or older than the configured hours.
  - `Security/AccessDeniedThrottle.cs` – singleton; keeps the time of the last `Access.Denied` entry of each user in a dictionary protected by a lock (atomic for parallel requests), uses `TimeProvider`, and removes the expired entries when the dictionary grows.
  - `Security/SecurityHeadersExtensions.cs` – `UseApiSecurityHeaders`: a small middleware that adds the four headers to the responses of `/api`.
- Server (changed files):
  - `Program.cs` – the order becomes: forwarded headers, exception handler, HSTS, HTTPS redirection, API security headers, CORS, request limits, authentication, authorization, controllers; calls `ProductionConfigurationCheck`, `AddRequestLimits`, `AddProxyHeaders` and the Data Protection extension.
  - `Services/ServiceCollectionExtensions.cs` – the Identity lockout options from `LockoutSettings`; registers `IAccessDeniedAudit`, `AccessDeniedThrottle` and `IReadinessService`.
  - `Services/AuthenticationCookieExtensions.cs` – the cookie keeps `HttpOnly`, `Secure`, `SameSite=Lax`; `ExpireTimeSpan` from `SessionSettings` (15 minutes), sliding expiration stays; the new `Events` object gets `OnValidatePrincipal` that first runs `AbsoluteSessionValidator` and then, when the principal is still valid, `SecurityStampValidator.ValidatePrincipalAsync` (the standard Identity handler that the current code overwrites); `OnRedirectToLogin` writes `UnauthenticatedResponse` for API requests; `OnRedirectToAccessDenied` calls `IAccessDeniedAudit` and then `AccessDeniedResponse`. `SecurityStampValidatorOptions` is configured with `ValidationInterval` from `SessionSettings` and the `TimeProvider` of the application (so that tests control the time). This is the only place where the `403` of the role policies and of `Forbid()` passes, so each `403` is seen once.
  - `Services/LoginService.cs` – `lockoutOnFailure: true`; a locked account (`IsLockedOut`) is written as `Login.LockedOut` and returns the same `InvalidCredentials`; the sign-in is made with `AuthenticationProperties` that carry the start time from `TimeProvider`; `LogoutAsync` writes the audit entry, calls `UserManager.UpdateSecurityStampAsync` for the user and signs out; a failed `IdentityResult` is logged with the user id and the error codes, an exception other than a cancellation is caught and logged, and in both cases the sign-out still runs and the response stays `204`. The administrator block check stays after the password and lockout checks.
  - `Entities/ActionName.cs` – `Login.LockedOut`, `Access.Denied`.
  - `DTOs/Requests/LoginRequest.cs` – `StringLength` 254 for the e-mail and 128 for the password with `ErrorMessage = "TooLong"` (as in `RegisterRequest`).
  - `Controllers/AuthController.cs`, `Controllers/ClassMembershipController.cs` – `[EnableRateLimiting(...)]` and `ProducesResponseType` 429 on register, login and join; `me` and `logout` return `UnauthenticatedResponse.Details()` instead of an empty `Unauthorized()`. All controllers (`AuthController`, `ClassController`, `ClassMembershipController`, `ClassTaskController`, `StudentSubmissionController`, `StudentTaskController`) declare every `401` with `typeof(ValidationProblemDetails)`, so the OpenAPI document matches the real body.
  - `Controllers/HealthController.cs` – new `GET /api/health/ready` (200, 503); `GET /api/health` is unchanged.
  - `appsettings.json` – example sections `Lockout`, `RateLimits`, `Session`, `ForwardedHeaders` (empty lists) and `DataProtection` (empty path); `AllowedHosts` stays `*` for development.
- Server (new files, services):
  - `Services/IAccessDeniedAudit.cs`, `Services/AccessDeniedAudit.cs` – takes the user id from the principal (nothing from the request), asks `AccessDeniedThrottle`, writes the entry through `IActionLogWriter`, and catches and logs a failure so the `403` stays unchanged.
  - `Authorization/UnauthenticatedResponse.cs` – the `401` `ValidationProblemDetails` with the code `Unauthenticated` (`Details()` builds it, `WriteAsync` writes it), built like `AccessDeniedResponse`; used by the cookie challenge and by the two `Unauthorized()` calls of `AuthController` (`me`, `logout`).
  - `Services/IReadinessService.cs`, `Services/ReadinessService.cs` – checks the database with `Database.CanConnectAsync` and a 3-second timeout; logs the failure; returns only true or false.
- Frontend:
  - `helpers/httpStatus.ts` – `TooManyRequests: 429`.
  - `helpers/tooManyRequestsMessage.ts` – „Per daug užklausų. Bandykite po minutės.“
  - `helpers/loginMessage.ts` – the single `401` text and the length texts.
  - `helpers/stateMessage.ts` – `sessionExpired` text that is true for inactivity and for the absolute end.
  - `helpers/validateLogin.ts` – the length limits 254 and 128.
  - `api/authApi.ts`, `api/classMembershipApi.ts` – the result types get the status 429.
  - `pages/LoginPage.tsx`, `pages/RegisterPage.tsx`, `pages/JoinClassPage.tsx` – show the `429` text; `LoginPage` also maps `TooLong`.
- Documentation: `README.md` (configuration table with the allowed ranges, production start rules, proxy and key folder settings, session times, health checks and the note that `/api/health/ready` is for the internal network only, restricted by the deployment), `docs/security-review.md` (sections 3.2, 3.4, 3.7, 3.9, 3.10, the found overwritten security stamp validation, the timing limitation, the failed stamp update, the inactivity tolerance and the table of limitations), `docs/ux.md` (E02 texts, the session message „Sesija baigėsi. Prisijunkite iš naujo.“, `429` texts), `docs/requirements.md` (FR-006 text and NFR-004 after the approval), `docs/architecture.md` (feature 026 in the list). The documents use careful wording (“limits”, “reduces”, “no later than”) and list what stays possible; they make no absolute promise of security.

## Server Request Changes

- `POST /api/auth/login` – 200, 400 (`TooLong` added), 401 (the same for all failures), 403 (`AccountBlocked`, unchanged), 429.
- `POST /api/auth/register` – 201, 400, 409, 429.
- `POST /api/classes/join` – existing codes and 429.
- `POST /api/auth/logout` – 204, 401 (the security stamp of the user is also updated).
- `GET /api/health` – 200 (unchanged). `GET /api/health/ready` – 200 `{ "status": "ready" }`, 503 `{ "status": "unavailable" }`.
- Every protected endpoint – a missing or expired session (inactivity, absolute time or changed security stamp) returns `401` with the ProblemDetails code `Unauthenticated`.
- Every `/api` response – the four security headers.

## Data Model Changes

- None. No migration. New action names `Login.LockedOut` and `Access.Denied` are values of the existing `Action` column.

## Testing Plan

- Unit tests (settings): zero, negative and too large values of every setting are rejected; the defaults are accepted; inactivity longer than the absolute time, a security stamp interval of 7.5 minutes or more with 15 minutes of inactivity, and an unreadable proxy or network entry are rejected; the message names the setting and has no value of a secret.
- Unit tests (`LoginService`): five wrong passwords lock the account; a locked account with the correct password returns `InvalidCredentials` and writes `Login.LockedOut`; an unknown e-mail and a wrong password return the same result; a successful login resets the counter; a blocked account that is not locked returns `Blocked`; the sign-in carries the start time; the logout updates the security stamp; with a failed `IdentityResult` and with an exception it logs the failure without secrets, still signs out and returns normally; a cancellation is not swallowed.
- Unit tests (`AccessDeniedThrottle` and `AccessDeniedAudit`): the first `403` of a user is written; a second within one minute is not; after one minute it is written again (controlled `TimeProvider`); 50 parallel calls for one user give exactly one entry; another user is independent; a missing user id writes nothing; a failing writer does not throw; the entry has no data from the request.
- Unit tests (`AbsoluteSessionValidator`): a session of 1 hour 59 minutes 59 seconds is accepted; a session of exactly 2 hours, an older one, and one without a start time are rejected.
- Unit tests (`ProductionConfigurationCheck`): production without the key folder, with a path that is a file, with `AllowedHosts` empty, `*`, and `example.com;*` throws; with correct values passes; Development and Testing pass without them; the message has no setting values.
- Unit tests (`ReadinessService`): true when the database answers; false when it does not and the failure is logged.
- Unit tests (`LoginRequest`): the e-mail of 255 and the password of 129 characters give `TooLong`.
- Integration tests (login): the same `401` body for a wrong password, an unknown e-mail and a locked account; the action log has `Login.LockedOut` and no e-mail address or password; the lockout ends after 15 minutes (controlled time); the login `403 AccountBlocked` is not written as `Access.Denied`.
- Integration tests (request limits): the test configuration sets the limits to login 5, class join 3 and registration 4 per minute; exactly 5 logins, 3 joins and 4 registrations are not answered with `429`, and the next request of each gives `429` with `Retry-After` and the code `TooManyRequests`; after the login counter is full the registration still passes; the other API endpoints have no limit. The production defaults (120, 60, 60) are checked in the unit test of the settings.
- Integration tests (forwarded headers): a listed proxy address makes `X-Forwarded-For` the client address and `X-Forwarded-Proto` the scheme; an unlisted source is ignored for both headers (a forged `X-Forwarded-Proto: https` does not skip the HTTPS redirection and does not change the scheme); `X-Forwarded-Host` is not used; an empty list trusts nothing; two clients behind the proxy have separate counters.
- Integration tests (access denied): a student calling a teacher endpoint gets `403` and one `Access.Denied` entry with only the user id and time; ten such calls in a minute give one entry; another student, a teacher on a foreign class (`Forbid()`) and a locked task also give `403` with one entry; a visitor gets `401` with the body and no entry.
- Integration tests (session, controlled time): an inactive session ends after 15 minutes (14 minutes still valid, 16 rejected); an active session, used every 5 minutes, is still valid after 1 hour 59 minutes and rejected at exactly 2 hours, accepted one second earlier (the sliding renewal does not extend it); regression test of the tolerance: requests at minutes 0, 4 and 18 end the session before the third request (gap of 14 minutes), requests at 0, 4 and 14 keep it, requests with a gap of 9 minutes 59 seconds keep it, and a gap of more than 15 minutes always ends it; with requests at minutes 0, 4 and 8 and then silence the session is rejected 16 minutes after the last request; a cookie without the start time is rejected; the cookie has `HttpOnly`, `Secure`, `SameSite=Lax`, no `Domain` and no expiry date.
- Integration tests (security stamp): the standard validation is active (a changed stamp is rejected after the 5-minute interval, and is still accepted just before it); with a request every minute and the cookie renewed, a stamp changed at minute 1 is rejected at the first request after minute 5, so the renewal does not postpone the check; the absolute check and the stamp check both reject in the same pipeline (a rejected absolute session does not call the database; a valid absolute session with a changed stamp is rejected); after a logout the copy of the old cookie is rejected after the interval; after `ChangePasswordAsync` the old cookie is rejected after the interval; the principal rebuilt by the stamp check still has the claims used by `GET /api/auth/me`.
- Integration tests (Data Protection): two application instances with the same temporary key folder accept the same cookie (the session survives a restart); production without a usable folder does not start.
- Integration tests (health and configuration): `/api/health` returns 200 without a session; `/api/health/ready` returns 200, and 503 without details when the database is stopped; a request with a host not in `AllowedHosts` is rejected; without allowed origins the response has no `Access-Control-Allow-Origin`; an `/api` response has the four headers and a frontend or OpenAPI path does not get the CSP; the OpenAPI document has the `429` responses and the ready endpoint, and every `401` response in it has the `ValidationProblemDetails` schema.
- Frontend tests: the login, registration and class join screens show the `429` text and keep the values; the login screen shows the single `401` text, the `TooLong` and the length errors; the session message is shown on the login page after a `401`.
- Existing tests that change: the session tests that use 29 and 31 minutes (`LoginEndpointTests`, `AuthMeEndpointTests`) use 14 and 16 minutes; `LoginServiceTests` expects 15 minutes; the integration fixtures that make many logins or registrations in one application instance raise the limits through one shared test configuration helper; `OpenApiProductionTests` and other tests that start the production environment get a temporary key folder and an allowed host in the test configuration.

## Technical Notes

- The outside answer never depends on the existence or the lockout of the account; the reason is only in the action log and the server log (the log has the user id, not the e-mail). The shorter time of a login for an unknown e-mail is not closed: the registration answers `409` for an existing e-mail anyway. It is written in `docs/security-review.md`.
- With `lockoutOnFailure: true`, `CheckPasswordSignInAsync` returns `LockedOut` on the fifth wrong attempt and for a locked account without checking the password, and it does not extend the lockout; a correct password resets the counter.
- The current code assigns a new `CookieAuthenticationEvents` object after `AddIdentity`, which replaced the Identity handler `SecurityStampValidator.ValidatePrincipalAsync`; the new handler calls it explicitly, so both mechanisms run. The default validation interval of Identity is 30 minutes; the feature sets 5 minutes. The validator checks the stamp when the ticket is older than the interval and then rebuilds the principal and renews the ticket, so a changed stamp ends the session at the first request after the interval.
- The absolute time is kept in an authentication property of the cookie. The sliding renewal and the renewal after the stamp check keep the properties and change only the issue and expiry times, so the start time stays. Nothing is stored in the database.
- The logout cannot end one session only, because the cookie is stateless; it updates the security stamp and ends all sessions of the user at the next check. Server-side sessions, JWT and refresh tokens are not used. When the update fails (a failed `IdentityResult`, a database exception), the logout still deletes the cookie in the browser and the failure is logged, but a copy of the cookie can stay valid until its inactivity or absolute end; this is written in `docs/security-review.md`.
- The cookie handler renews the ticket when more than half of the inactivity time has passed, and the stamp check renews it after each success. The stamp check runs when the ticket is older than the interval. The interval (5 minutes) is shorter than half of the inactivity time (7.5 minutes), so a renewal cannot come before a due check; `SessionSettingsValidator` forbids a longer interval. The same renewals make the inactivity time inexact: a gap of less than 10 minutes between requests always keeps the session, a gap of more than 15 minutes always ends it, and a gap from 10 to 15 minutes depends on the last renewal (requests at minutes 0, 4 and 18 end the session); an exact time would need a record of every request (not added).
- Blocking an account (feature 021) must call `UpdateSecurityStampAsync`; the end of the sessions then follows from the stamp check. `IsBlocked` is not read on every request.
- `ForwardedHeadersMiddleware` trusts every source when both lists are empty, so the middleware is added only when a proxy address or network is configured. The default `ForwardLimit` of 1 keeps only the last address of the header. The Docker network range is set by the deployment feature.
- The request limits are named policies on the three actions only; there is no global limiter, so the health checks and the frontend files are not limited. The partition key is the connection address after the forwarded headers are applied.
- The `403` audit throttle is kept in the memory of one process; two instances would write one entry per instance. This is accepted for one server.
- A failed write of the `403` entry is logged and does not change the `403` response, unlike the login audit, which must exist before the cookie (NFR-023). The writer uses the `DbContext` of the request; the services return `Forbidden` before they change any entity, so no other pending change is saved with the entry.
- The `401` of the cookie challenge and the two `Unauthorized()` calls of `AuthController` use the same `ValidationProblemDetails`; the frontend still relies on the status code only.
- The cookie keeps `SameSite=Lax` (together with the CSRF token for unsafe requests). The `__Host-` name prefix is not used (YAGNI; it needs a secure connection also in development).
- The folder rights of the Data Protection keys (only the application user) are set by the deployment feature; the README states the requirement, and the production check fails when the folder is not writable.
- `/api/health/ready` shows only `ready` or `unavailable`, but it touches the database; the deployment feature must make it reachable from the internal network only (Caddy and the Docker health check). `/api/health` can stay public.
- Headers of the frontend files (`Content-Security-Policy` with the GBIF photo hosts and `tile.openstreetmap.org`, `Referrer-Policy: strict-origin-when-cross-origin`, `Strict-Transport-Security`, `X-Content-Type-Options`, `frame-ancestors 'none'`) are written in the README for the deployment feature.
- Production settings are given by the environment variables (for example `AllowedHosts`, `Cors__AllowedOrigins__0`, `DataProtection__KeysPath`, `ForwardedHeaders__KnownNetworks__0`); no real value is committed.

## Constitution Check

- **1. Code quality:** complies. Each new class has one responsibility and stays below 200 lines; React file names follow the naming rules; no duplicated rule (one place for each `403`, one message helper for `429`, one validator pipeline for the cookie).
- **2. Architecture:** complies. Controllers only call services and carry attributes; the logic is in services and small classes of `Security/`; `ApplicationDbContext` is used directly (no Repository); DTOs are used at the API boundary; no schema change.
- **3. Testing:** complies. FR-001–FR-018 and VT-001–VT-002 are covered by the tests in the testing plan, including the authorization tests and the failure cases.
- **4. Security:** complies. ASP.NET Core Identity lockout and security stamp are used (no own lockout, session store or cryptography); the answers do not reveal accounts; secrets are not stored in Git; production configuration and all security settings are checked at the start (FR-018); no password, cookie or token is logged.
- **5. Version control:** complies. The work is done in branch `026-production-readiness`, created from an updated `main`, and enters through a Pull Request.
- **6. Documentation:** complies. The specification is written before the code; README and `docs/` are updated in the same feature.
- **7. AI assistance:** complies. The code is reviewed and tested by the student; the Pull Request gets a separate AI review.
- **8. Simplicity:** complies. No new library, table, background service or custom lockout; standard ASP.NET Core mechanisms only.

**No exceptions. The plan complies with the constitution.**
