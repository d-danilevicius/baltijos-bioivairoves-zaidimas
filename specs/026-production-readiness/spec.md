# Feature Specification: Production readiness

**Feature folder:** `specs/026-production-readiness`
**Status:** draft
**Related project requirements:** FR-006 (text changed), NFR-002, NFR-004 (changed), NFR-012, NFR-023, NFR-024 (`docs/requirements.md`); security rules of `docs/architecture.md` (HTTPS, CORS, secrets, errors, logs); limitations of `docs/security-review.md` (sections 3.2, 3.4, 3.7, 3.9, 3.10)
**Related screens:** E01 Registration, E02 Login, E05 Join a class (`docs/ux.md`)

**Why this feature is needed:** “I want the application to be safer on a public server so that guessing passwords or class codes, forging addresses and reusing stolen sessions are limited, and sessions are not lost when the server restarts.” (user story 1). `docs/requirements.md` has no functional requirement for this work; the requirements below are new and belong only to this feature (see Clarifications).

## User Scenarios and Acceptance Scenarios

### User Story 1 – Limiting login attempts and requests (Priority: P1)

**User story:** As the owner of the application, I want repeated wrong passwords and automatic requests to be limited so that an account or a class code cannot be guessed.

**Independent verification:** After 5 wrong passwords the account is locked for 15 minutes, even with the correct password, and the response looks the same as for a wrong password; after the limit of an endpoint is exceeded the server returns 429.

**Acceptance scenarios:**

1. **Account lockout:** **Given** an account, **when** 5 wrong passwords are entered in a row, **then** the account is locked for 15 minutes (the lockout of ASP.NET Core Identity).
2. **Same response:** **Given** a wrong password, an unknown e-mail, a locked account or a correct password for a locked account, **when** the login is called, **then** the response is the same `401` with the error code `InvalidCredentials`; the real reason is saved only in the action log (`Login.LockedOut` for a locked account, `Login.Failed` as before) and in the server log without the e-mail address.
3. **Correct password during the lockout:** **Given** a locked account, **when** the correct password is entered, **then** the login is rejected as in scenario 2 and the lockout time is not extended by the rejected attempt.
4. **Reset of the counter:** **Given** an account that has some wrong attempts, **when** the login succeeds, **then** the counter of wrong attempts is reset.
5. **Blocked account:** **Given** an account blocked by an administrator (`IsBlocked`, feature 002) that is not locked out, **when** the correct password is entered, **then** the response is the same `403 AccountBlocked` as before; the lockout and the administrator block are separate things.
6. **Request limits:** **Given** one client address, **when** it sends more requests in one minute than the limit of the endpoint, **then** the server returns `429` with the error code `TooManyRequests` and the header `Retry-After`. The limits are: `POST /api/auth/login` 120, `POST /api/classes/join` 60, `POST /api/auth/register` 60 requests per minute per address. Each endpoint has its own counter; the counters are not added together.
7. **Shared school address:** **Given** many students of one school who use the same public address, **when** they log in during one lesson, **then** normal use stays below the limits; the lockout of one account does not affect other accounts.
8. **Screens:** **Given** the registration, login and class join screens, **when** the server returns `429`, **then** the screen shows „Per daug užklausų. Bandykite po minutės.“ and keeps the entered values (the password is cleared as before on the login screen).
9. **Login text:** **Given** the login screen, **when** the server returns `401`, **then** the screen shows one text for all cases: „Neteisingas el. paštas ar slaptažodis arba paskyra laikinai užrakinta. Bandykite vėliau.“ (approved by the user).

### User Story 2 – Correct client address behind the proxy (Priority: P1)

**User story:** As the owner, I want the server to know the real client address behind the reverse proxy so that the request limit is applied to the real client and cannot be bypassed.

**Independent verification:** A request with a forged `X-Forwarded-For` header from a not trusted source does not change the client address.

**Acceptance scenarios:**

1. **Trusted proxy:** **Given** a request that comes from a proxy address or network listed in the configuration, **when** it has `X-Forwarded-For` and `X-Forwarded-Proto`, **then** the server uses the forwarded client address and the https scheme.
2. **Forged headers:** **Given** a request that does not come from a listed proxy, **when** it has `X-Forwarded-For` or `X-Forwarded-Proto`, **then** both are ignored: the real connection address and the real scheme are used, and a forged `X-Forwarded-Proto: https` does not skip the HTTPS redirection. Other forwarded headers (for example `X-Forwarded-Host`) are not used at all.
3. **Empty configuration:** **Given** no proxy is listed in the configuration, **then** no forwarded header is trusted.
4. **Order:** **Given** the request pipeline, **then** the forwarded headers are processed before the HTTPS redirection and before the request limits.

### User Story 3 – Data Protection keys survive a restart (Priority: P1)

**User story:** As a user, I want to stay logged in after the server is restarted or updated so that I do not lose my work.

**Independent verification:** A session cookie issued before a restart is accepted after the restart.

**Acceptance scenarios:**

1. **Keys saved:** **Given** the production environment, **when** the application starts, **then** the Data Protection keys are stored in a folder set by the configuration; the application name is fixed.
2. **Restart:** **Given** a logged-in user, **when** the application is restarted with the same folder, **then** the cookie is still accepted if it has not expired (inactivity and absolute time of User Story 5).
3. **Missing or not writable folder:** **Given** the production environment, **when** the folder is not configured, does not exist and cannot be created, or a test file cannot be written and deleted in it, **then** the application does not start and the log states the reason (without any key data).
4. **Other environments:** **Given** the Development or Testing environment, **then** the application starts without the folder.
5. **Folder rights:** **Given** the deployment, **then** the documentation states that only the application user can read and write the folder (the folder itself is created by the deployment feature).

### User Story 4 – Audit and authentication gaps (Priority: P2)

**User story:** As the owner, I want the known gaps of the security review closed so that the authentication and the audit behave the same for every failure.

**Independent verification:** An e-mail or password that is too long returns `400`; a `403` is saved in the action log once; a `401` has a ProblemDetails body.

**Acceptance scenarios:**

1. **Login input length:** **Given** the login request, **when** the e-mail is longer than 254 characters or the password is longer than 128 characters, **then** the server returns `400` with the error `TooLong` per field and does not look up the account.
2. **Access denied is logged:** **Given** a logged-in user, **when** the server returns `403` for a role policy, an owner check or a locked task (`Forbid()`), **then** one entry `Access.Denied` is saved in the action log with the user identifier and time, and nothing from the request (no address, no body, no cookie, no token) (NFR-023, NFR-024).
3. **No duplicate:** **Given** the login `403 AccountBlocked`, **then** it is not saved again as `Access.Denied`; it keeps its existing entry.
4. **Flood limit:** **Given** one user who receives many `403` responses, **when** the responses come within one minute, **then** only the first one is saved in the action log, also when the responses come at the same time (parallel requests); a failure to save the entry does not change the `403` response.
5. **401 format:** **Given** a missing or expired session, **when** a protected endpoint is called, **then** the server returns `401` as `ValidationProblemDetails` with the error code `Unauthenticated` (also for the `401` of `GET /api/auth/me` and `POST /api/auth/logout` without the claims); the frontend opens the login page with the session message.

### User Story 5 – Session security (Priority: P1)

**User story:** As a user and as the owner, I want a session to end after a short inactivity and after a fixed time, and a copied cookie to stop working after a logout, a changed password or a blocked account, so that a stolen cookie can be used for a limited time only.

**Independent verification:** An active session ends 2 hours after the login; an inactive one after 15 minutes; after a logout or a security stamp change an old copy of the cookie is rejected at the next check.

**Acceptance scenarios:**

1. **Inactivity:** **Given** a logged-in user, **when** 15 minutes pass without a request, **then** the next protected request returns `401` (NFR-004, changed from 30 minutes). The standard `SlidingExpiration` does not count exactly 15 minutes from the last request (see scenario 1a).
1a. **Tolerance of the inactivity time:** **Given** the default settings, **then** a gap between two requests of less than 10 minutes always keeps the session, a gap of more than 15 minutes always ends it, and a gap from 10 to 15 minutes keeps it or ends it depending on the time of the last renewal of the cookie. Example: requests at minutes 0, 4 and 18 – the session ends before the third request, although the gap between the second and the third is 14 minutes, because the cookie issued at minute 0 expires at minute 15 and was not renewed at minute 4; requests at minutes 0, 4 and 14 keep the session.
2. **Absolute time:** **Given** a user who uses the application all the time, **when** 2 hours pass since the login, **then** the next protected request returns `401` and the user logs in again; a request at exactly 2 hours is rejected, a request one second earlier is accepted.
3. **Sliding does not extend the absolute time:** **Given** the sliding renewal of the cookie, **when** the cookie is renewed many times, **then** the session start time of the cookie does not change and the absolute end stays at 2 hours.
4. **Both checks work together:** **Given** a request, **then** the absolute time check and the standard ASP.NET Core Identity security stamp check both run in the cookie validation; one does not replace the other.
5. **Security stamp interval:** **Given** a changed security stamp of the user, **when** the old cookie is used, **then** it is rejected at the first request after the validation interval of 5 minutes (it may still be accepted during the interval) and the user is logged out.
5a. **Renewal does not postpone the check:** **Given** a user who makes a request every minute, **when** the cookie is renewed, **then** the security stamp is still checked at the first request after 5 minutes since the last issue or check; this holds only when the interval is shorter than half of the inactivity time, so the configuration is rejected otherwise (scenario 9 of User Story 6).
6. **Logout:** **Given** a user who logs out, **then** the server also updates the security stamp of the user, so that a copy of the cookie stops working at the next check (at most 5 minutes later); the sessions of the same user in other browsers end too (approved, see Clarifications).
6a. **Failed stamp update:** **Given** a logout, **when** the update of the security stamp returns a failed `IdentityResult` or throws an exception (not a cancellation), **then** the failure is written to the server log (user identifier and error codes, no secrets), the browser is still signed out and the response is `204`; a copy of the cookie can stay valid until its inactivity or absolute end. This limitation is written in the documentation.
7. **Password change:** **Given** a user whose password is changed through ASP.NET Core Identity, **then** the stamp changes (Identity does it) and the older sessions end at the next check. The password change screen does not exist yet; the behaviour is verified by a test.
8. **Blocked account:** **Given** an account that an administrator blocks (feature 021), **then** the block action must update the security stamp, so that the active sessions end at the next check (at most 5 minutes); this feature provides and tests the mechanism and does not add a database query to every request.
9. **Cookie flags:** **Given** the login response, **then** the cookie is `HttpOnly`, `Secure`, `SameSite=Lax`, has no `Domain`, and is a session cookie (no persistent date).
10. **Restart:** **Given** a logged-in user, **when** the application restarts with the same Data Protection folder, **then** the session is still valid if neither the inactivity nor the absolute time has ended.
11. **Session message:** **Given** a session that ended (inactivity or absolute time), **when** the user opens a protected page, **then** the login page shows „Sesija baigėsi. Prisijunkite iš naujo.“
12. **Message after a failed login:** **Given** the login page shows the session ended message, **when** the user submits the form, **then** that message disappears and only the result of the attempt (for example the error text) is shown.

### User Story 6 – Health checks and production configuration (Priority: P2)

**User story:** As the owner, I want two health checks, the addresses and host names set by the environment and safe response headers so that the server can be monitored and does not accept foreign host names.

**Independent verification:** `GET /api/health/ready` returns 503 when the database is not reachable while `GET /api/health` still returns 200.

**Acceptance scenarios:**

1. **Liveness:** **Given** the application is running, **when** `GET /api/health` is called, **then** it returns `200` with `{ "status": "ok" }` and does not use the database (unchanged).
2. **Readiness:** **Given** the application, **when** `GET /api/health/ready` is called, **then** it returns `200` with `{ "status": "ready" }` when the database answers within a short time, and `503` with `{ "status": "unavailable" }` when it does not; the response has no error text, connection data or infrastructure data; the reason is written to the server log.
3. **No limits:** **Given** the two health endpoints, **then** they have no request limit and need no session.
4. **Allowed hosts:** **Given** the production environment, **when** `AllowedHosts` is empty or any of its entries contains `*` (also together with other domains), **then** the application does not start; **when** a request has a host name that is not listed, **then** the server rejects it.
5. **CORS:** **Given** no allowed origins in the configuration, **then** no foreign origin is allowed (the response has no `Access-Control-Allow-Origin`).
6. **CSRF and HTTPS:** **Given** the application, **then** the existing CSRF protection, the HTTPS redirection and HSTS are unchanged.
7. **Response headers:** **Given** any response of `/api`, **then** it has `X-Content-Type-Options: nosniff`, `Referrer-Policy: no-referrer`, `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'` and `X-Frame-Options: DENY`; the headers of the frontend files are set by the deployment feature.
8. **OpenAPI:** **Given** the OpenAPI document, **then** every `401` response of a protected endpoint has the `ValidationProblemDetails` schema, and it shows the new `429` responses, the `/api/health/ready` endpoint and no removed code.
9. **Configuration values:** **Given** the security settings (VT-002), **when** a value is zero, negative or outside its range, a proxy address or network cannot be read, or the security stamp interval is not shorter than half of the inactivity time, or the inactivity time is longer than the absolute time, **then** the application does not start in any environment and the log names the setting, not a secret.

## Edge Cases

- The lockout is counted per account, the request limit per client address; one does not replace the other.
- An attacker can lock a known account by sending wrong passwords; the lockout is limited to 15 minutes and the request limit slows the attacker. This is accepted for this feature.
- A student who is locked waits 15 minutes; there is no unlock by e-mail in this feature.
- The request limit counts all requests of the endpoint, including the correct ones.
- When the real client address is not known, the request is counted in a common group.
- The request limits apply to the three endpoints only, not to the frontend files and not to other API endpoints.
- A session cookie issued before this feature has no start time and is rejected once; the user logs in again.
- The `403` audit does not change the existing audit order of the login (NFR-023).
- The lockout check comes before the administrator block check, so a locked account with a correct password gets `401`, not `403`.
- A copied cookie can be used until the next security stamp check (at most 5 minutes after the stamp changes); a shorter interval means a database query on more requests.
- The inactivity time is not exact (scenario 1a of User Story 5): a gap of less than 10 minutes between requests always keeps the session, a gap from 10 to 15 minutes may end it. An exact time would need a server-side record of the last request, which is not added (KISS).
- If the update of the security stamp fails at the logout, a copied cookie can stay valid until its inactivity or absolute end.
- The response time of a login for an unknown e-mail can differ from the time for a known one; this is not closed here (see Clarifications).
- A teacher who is inactive for more than 15 minutes (for example while writing a long task) must log in again; the form data is lost as before.

## Requirements

### Functional Requirements

- **FR-001:** The server MUST lock an account for a configured time after a configured number of wrong passwords in a row, using the lockout of ASP.NET Core Identity (defaults 15 minutes and 5 attempts).
- **FR-002:** The server MUST return the same `401 InvalidCredentials` for a wrong password, an unknown e-mail and a locked account, and MUST save the real reason only in the action log and the server log.
- **FR-003:** The server MUST limit the requests per client address per minute separately for `POST /api/auth/login` (120), `POST /api/classes/join` (60) and `POST /api/auth/register` (60), return `429 TooManyRequests` with `Retry-After`, and read the three limits from the configuration.
- **FR-004:** The server MUST use `X-Forwarded-For` and `X-Forwarded-Proto` only from the proxy addresses and networks listed in the configuration, MUST use none when the list is empty, and MUST process them before the HTTPS redirection and the request limits.
- **FR-005:** The server MUST store the Data Protection keys in a folder set by the configuration, MUST fix the application name, and MUST NOT start in the production environment when the folder is not set or cannot be written.
- **FR-006:** The server MUST limit the length of the login e-mail (254) and password (128) and return the errors per field.
- **FR-007:** The server MUST save every `403` for a logged-in user once in the action log without request data, at most one entry per user per minute also for parallel requests, and MUST NOT duplicate the existing login entries.
- **FR-008:** The server MUST return `401` for a missing or expired session as `ValidationProblemDetails` (the same type as the `403` and the login `401`) with the error code `Unauthenticated`, and the OpenAPI document MUST declare the same type for every `401`.
- **FR-009:** The server MUST end a session when 2 hours (configurable) have passed since the login (at exactly 2 hours the session is rejected) even when the user is active; the renewal of the cookie MUST NOT change the session start time.
- **FR-010:** The server MUST end a session no later than 15 minutes after the last request (configurable; NFR-004).
- **FR-011:** The server MUST keep the standard ASP.NET Core Identity security stamp validation, MUST set its interval to 5 minutes (configurable, shorter than half of the inactivity time), and MUST run it together with the absolute time check.
- **FR-012:** The logout MUST update the security stamp of the user; when the update fails, the server MUST log the failure and still sign the browser out.
- **FR-013:** `GET /api/health` MUST stay a check of the application only, and `GET /api/health/ready` MUST check the database and return `200` or `503` without error or connection details.
- **FR-014:** `AllowedHosts` and the allowed CORS origins MUST be set by the environment configuration; in production `AllowedHosts` MUST NOT be empty or contain `*`.
- **FR-015:** The responses of `/api` MUST have the four headers of scenario 7 of User Story 6.
- **FR-016:** The registration, login and class join screens MUST show the text of the `429` response; the login screen MUST show the one text of the `401` response; the session message MUST be true for inactivity and for the absolute end.
- **FR-017:** The OpenAPI document MUST describe the changed and new responses, including the `401` type of FR-008.
- **FR-018:** The server MUST check the security settings at the start (VT-002) and MUST NOT start with a zero, negative or out of range value or an unreadable proxy entry.

### Key Entities

- **Action log entry (changed):** gets two new action names, `Login.LockedOut` and `Access.Denied`; no new table and no migration.
- **Account (unchanged):** uses the lockout fields and the security stamp of ASP.NET Core Identity (`AccessFailedCount`, `LockoutEnd`, `LockoutEnabled`, `SecurityStamp`), which exist in the Identity tables already.
- **Session cookie (changed):** the authentication properties get the session start time; nothing is stored in the database.

### Validation Rules

- **VT-001:** Login e-mail – up to 254 characters; login password – up to 128 characters.
- **VT-002:** These values are read from the configuration, with these defaults and allowed ranges: lockout attempts 5 (1–100) and lockout time 15 minutes (1–1440); request limits 120, 60 and 60 per minute (each 1–10000); absolute session 2 hours (1–24); inactivity 15 minutes (1–1440 and not longer than the absolute time); security stamp interval 5 minutes (1–60 and shorter than half of the inactivity time); trusted proxies none; key folder none. The values in the repository are examples without secrets.

## Success Criteria

- **SC-001:** Requirements FR-001–FR-004, FR-006–FR-008, FR-013–FR-015, FR-017 and FR-018 are verified by backend unit and integration tests (lockout and its reset, the same `401` in all cases, the action log reasons, separate `429` counters with `Retry-After`, a forged header ignored, a listed proxy trusted, an empty list trusting nothing, length limits, `403` logged once without duplicate, without request data and under parallel requests, `401` body, health 200 and ready 503 without details, a not allowed host, wildcard hosts, no CORS header without origins, the response headers, the OpenAPI document).
- **SC-002:** Requirements FR-005 and FR-009–FR-012 are verified by backend tests with the controlled time: inactivity 15 minutes, absolute 2 hours for an active user, the sliding renewal not extending the absolute time, the security stamp rejecting an old cookie after the interval, a logout and a password change ending an old cookie, both checks running together, the cookie flags, the session surviving a restart with the same key folder, the production start without a usable folder failing, the stamp check not postponed by the renewal, the inactivity limit with requests in between, and a failed stamp update at the logout.
- **SC-003:** Requirement FR-016 is verified by frontend tests of the three screens with a `429` response, of the login screen with a `401` response and of the session message.

## Clarifications

- Q: Why does this feature have its own requirements? → A: `docs/requirements.md` describes the functions for users and has only NFR-002 and the security lines of `docs/architecture.md` for production. The new requirements are written here; they can be added to `docs/requirements.md` after approval.
- Q: Why not a separate `423` response for a locked account? → A: A separate response would show that the e-mail exists. The external answer is the same `401` and the real reason is saved in the audit log. The text of the screen is approved (User Story 1, scenario 9); `docs/ux.md` (E02), `FR-006` and `loginMessage.ts` change together.
- Q: What are the numbers? → A: Approved by the user: 5 wrong passwords, 15 minutes of lockout, 120 login, 60 class join and 60 registration requests per minute per address, an absolute session of 2 hours, an inactivity limit of 15 minutes and a security stamp interval of 5 minutes. All are configurable.
- Q: What does the current code do with the security stamp? → A: **Found in the current code:** `AddIdentity` sets `OnValidatePrincipal = SecurityStampValidator.ValidatePrincipalAsync` for the application cookie, but `AuthenticationCookieExtensions` then assigns a new `CookieAuthenticationEvents` object, so the standard validation is not active now (the default interval is also 30 minutes). This feature restores it and adds the absolute check in the same handler.
- Q: How does the cookie validation run? → A: One `OnValidatePrincipal` handler: first the absolute time check (no database), then `SecurityStampValidator.ValidatePrincipalAsync` (checks the stamp every 5 minutes and rebuilds the principal). The renewal of the cookie keeps the authentication properties, so the start time is not changed by the sliding expiration.
- Q: What happens with a stolen cookie after a logout? → A: The cookie is stateless; a logout only deletes the cookie in the browser. Approved decision: the logout updates the security stamp, so a copy stops working at the next check (at most 5 minutes). The price is that the user is also logged out from other browsers. If the update fails, the failure is logged and the copy can stay valid until its inactivity or absolute end. A per-session store, JWT or refresh tokens are not used (KISS).
- Q: Does the cookie renewal postpone the security stamp check? → A: The cookie is renewed when more than half of the inactivity time has passed, and after every successful stamp check; the check runs when the ticket is older than the interval. With the interval (5 minutes) shorter than half of the inactivity time (7.5 minutes) the check always comes first, so the renewal does not postpone it. A longer interval could postpone it for an active user, so the configuration check forbids it.
- Q: How exact is the inactivity time? → A: Not exact. Because the renewal is done only after half of the time and after each stamp check, a gap of less than 10 minutes always keeps the session, a gap of more than 15 minutes always ends it, and a gap from 10 to 15 minutes depends on the last renewal (with the default settings). A user who makes requests at 0, 4 and 18 minutes is logged out, although the last gap is 14 minutes. An exact time would need a server-side record of every request (not added).
- Q: How are active sessions ended when an account is blocked, without feature 021? → A: By the security stamp. The block action of 021 must call `UpdateSecurityStampAsync`; the sessions end at the next check (at most 5 minutes). A per-request check of `IsBlocked` is not added, because it is a database query for every request. This feature tests that a stamp update ends the session.
- Q: What about the response time of a login for an unknown e-mail? → A: It can be shorter than for a known e-mail (no password hashing). It is not closed in this feature, because the registration endpoint already answers `409` for an existing e-mail (FR-006 of feature 001), so the existence of an e-mail can be checked there, and the request limits slow both ways. It is written in `docs/security-review.md` as a known limitation.
- Q: Which security headers does this feature set, and which the deployment? → A: This feature sets four headers on `/api` responses (small middleware, no library). The deployment feature (Caddy) sets, for the frontend files: `Content-Security-Policy` (own scripts and styles, `img-src` with the GBIF photo hosts and `tile.openstreetmap.org`, `connect-src` own origin, `frame-ancestors 'none'`), `X-Content-Type-Options`, `Referrer-Policy: strict-origin-when-cross-origin` (the map tiles need a referrer), `Strict-Transport-Security` and removal of the `Server` header.
- Q: Which requirement text changes because of the new times? → A: Approved by the user: `NFR-004` (30 minutes → no later than 15 minutes after the last request and 2 hours absolute), `docs/ux.md` E02, `README.md` (30 minutes) and `frontend/src/helpers/stateMessage.ts` get the text „Sesija baigėsi. Prisijunkite iš naujo.“ The tests that use 29 and 31 minutes change to 14 and 16 minutes. A user who is inactive for a long time must log in again (accepted).
- Q: Who restricts access to `/api/health/ready`? → A: The deployment feature (Caddy and the Docker health check): the endpoint is reachable from the internal network only. The application returns no details, so the answer `ready` or `unavailable` is all that is shown.
- Q: How are the guarantees worded in the documentation? → A: Without absolute promises: the documents say that a measure “limits”, “reduces” or “ends no later than”, and list what stays possible (a copied cookie until the next check, a failed stamp update, the timing of the login).
- Q: Where are the Data Protection keys stored? → A: In a folder from the configuration (for the deployment, a Docker volume). The deployment itself belongs to the next feature.

All points are approved; there is no open point before the implementation.

## Assumptions

- The assumptions and constraints of `docs/requirements.md` (section 11) apply.
- The application is deployed behind one reverse proxy (Caddy) in a Docker network (the deployment is the next feature).
- No new libraries are needed: Identity lockout and security stamp, the ASP.NET Core rate limiter, forwarded headers and Data Protection are part of ASP.NET Core.
- One application instance is run (the audit limit of `403` is kept in the memory of the process).

## Dependencies

- Features: 002-login (login service, action log, blocked account), 003-access-control (`403` response), 008-join-class (`POST /api/classes/join`), 001-registration (`POST /api/auth/register`), 023-openapi-documentation (documented status codes).

## Scope Boundaries

**In scope:**
- Lockout, request limits, forwarded headers, Data Protection key storage and check, login length limits, the `403` audit, the `401` format, the session times, the security stamp validation and its update at the logout, the two health checks, the production host and CORS configuration, the four API response headers, the `429`, `401` and session texts on the screens, OpenAPI, README and `docs/security-review.md` update.

**Out of scope:**
- Docker, Caddy (including the headers of the frontend files and the restriction of `/api/health/ready` to the internal network), the server, the domain, the key folder creation and the database backup (the deployment feature).
- The block action and the screens of account blocking and deletion (021, 022); only the security stamp mechanism is provided.
- A password change screen, unlocking an account by e-mail, password reset, password complexity rules, two-factor login.
- Server-side session storage, JWT and refresh tokens.
- Central log collection and alerting.
- Everything that belongs to the other features of the list in `docs/architecture.md` (section 6).
