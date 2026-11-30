# Security Review

**Date:** 2026-10-18
**Reviewed state:** `main` after features 001 (registration), 002 (login), 003 (access control) and 023 (OpenAPI documentation).
**Method:** manual review of the code, configuration and tests against the OWASP Top 10 (2025) categories and the relevant OWASP ASVS areas (authentication, session management, access control, input validation, error handling and logging). Dependencies were checked with `dotnet list backend/Project.slnx package --vulnerable --include-transitive` and `npm audit`.

Features 004–022 are not implemented yet. Where a risk belongs to a later feature (for example ownership of classes, tasks and uploaded photos), this document states it as a remaining limitation and names the feature that must add the control and its test.

## 1. Protected assets

| Asset | Why compromise matters |
|---|---|
| User accounts (student, teacher, administrator) | An attacker could act as the user. A teacher account could read student results; an administrator account could block or delete accounts. |
| Passwords | Reused passwords would let an attacker enter other services of the same person. |
| Authentication cookie and CSRF token | A stolen cookie is a full session of the user until it expires. A missing CSRF check would let another site send requests as the user. |
| Personal data (e-mail address, user name, role) | Exposure harms the privacy of students, who may be minors. |
| Student answers and results (later features) | Another user could read or change a student's work and points. |
| Uploaded photos (feature 015, not implemented) | Photos can contain GPS metadata and can expose the location of protected species. |
| Protected species locations (feature 013, not implemented) | Exact coordinates could lead to disturbing or collecting protected species. This is a core rule of the project. |
| Administrative functions (blocking, deleting accounts) | Misuse removes access of other users or deletes their data. |
| Application secrets (database connection string, database password) | They give full access to all data. |
| Action log | Changing or reading it would hide or expose who did what. |

## 2. Threat model

| Threat | Actor | Impact | Control | Verification |
|---|---|---|---|---|
| Calling a protected endpoint without a session | Anonymous visitor | Access to protected data | `[Authorize]` and role policies; API returns 401 | `GetAuthMe_NoSession_Returns401`, `TestPolicyEndpoint_NoSession_Returns401` |
| A user calls an endpoint of another role (for example a student calls a teacher endpoint) | Authenticated user | Privilege escalation | Role policies Student, Teacher, Administrator checked on the server; 403 with `AccessDenied` | `TestPolicyEndpoint_NonMatchingRole_Returns403WithAccessDenied`, `AuthorizeAsync_RoleAgainstPolicyMatrix_ReturnsExpectedResult` |
| Registering as administrator | Anonymous visitor | Full control of the application | `RegisterRequest.Role` accepts only `Student` or `Teacher` | `Post_Register_AdministratorRole_Returns400`, `RegisterRequest_RoleRequiredAndAllowed_InvalidWhenMissingOrAdministrator` |
| User A changes an identifier to read or edit data of user B | Authenticated user | Access to another user's data | Ownership checks in the services of features 007, 009, 011, 018, 019, 020 (not implemented yet) | Negative integration test in each of those features |
| Cross-site request forgery | Malicious web page | Actions performed as the logged-in user | SameSite=Lax cookie, antiforgery token header `X-CSRF-TOKEN` required for unsafe requests of endpoints that use the session (`POST /api/auth/register` and `POST /api/auth/login` are exempt, see 3.6) | `Logout_CsrfAndAuthenticationBehaviour` |
| Invalid or oversized input | Any client | Errors, bad data | Server-side validation with data annotations, 400 with error codes. Registration has format and length checks; login checks only that the fields are present (see section 4) | `RegisterRequestValidationTests`, `Login_ScenarioEmptyEmailAndPassword_Returns400WithRequiredErrors` |
| Guessing passwords (credential attack) | Anonymous visitor | Account takeover | Passwords hashed by ASP.NET Core Identity; same error for unknown account and wrong password | `WrongPasswordAndUnknownEmail_Return401WithInvalidCredentials`. Limitation: no lockout or rate limiting (see 3.7) |
| Secrets in Git | Anyone with repository access | Database access | `.env` and local settings are ignored; connection string in user secrets; `.env.example` has placeholders only | `git ls-files` shows no secret files; see 3.2 |
| Vulnerable dependencies | Attacker using a known flaw | Remote exploitation | Dependency scan; patched `System.Security.Cryptography.Pkcs` version | Scan result in 3.3 |
| Stack trace or database error shown to a user | Any user | Information disclosure | `GlobalExceptionHandler` returns a generic ProblemDetails | `GlobalExceptionHandlerTests` |
| Password written to the log | Anyone with log access | Credential exposure | Logs contain only user id and action | `ActionLog_RecordsLoginFailedSuccessAndLogout_AndNoPasswordsInLogsOrActionLog`, `RegistrationServiceTests` |

## 3. Review by OWASP category

### 3.1 Broken Access Control
- **Risk:** vertical escalation (a student uses a teacher or administrator function) and horizontal escalation (user A reads user B's data).
- **Application area:** `Authorization/` (role policies), `AuthController`, later all feature controllers.
- **Existing protection:** the policies `Student`, `Teacher` and `Administrator` are enforced on the server. The API returns 401 without a session and 403 with `AccessDenied` for a wrong role (no redirects). The frontend `ProtectedRoute` only improves usability.
- **Remaining limitation:** ownership checks do not exist yet because the application has no owned data. Features 007, 009, 011, 018, 019 and 020 must check ownership in the service and include a test that uses another user's identifier.
- **Verification:** `AccessControlEndpointTests`, `AccessPolicyTests`, `AuthMeEndpointTests`.

### 3.2 Security Misconfiguration
- **Risk:** open CORS, unencrypted traffic, exposed documentation or secrets in configuration.
- **Application area:** `Program.cs`, `appsettings.json`, `.gitignore`, `docker-compose.yml`.
- **Existing protection:**
  - CORS allows only the origins from `Cors:AllowedOrigins`, which is empty by default (feature 027): the frontend and the API use one origin (Caddy in production, the Vite proxy in development); there is no `AllowAnyOrigin`. `CorsTests` check Production and Development.
  - `UseHttpsRedirection` is enabled and `UseHsts` is used outside Development.
  - The authentication cookie is `HttpOnly`, `Secure` (always) and `SameSite=Lax`.
  - The OpenAPI document and the Scalar page are mapped only in Development (production returns 404).
  - `.env`, `appsettings.Development.json`, `appsettings.Local.json` and `secrets.json` are in `.gitignore`. The connection string is kept in .NET user secrets. `.env.example` contains only a placeholder.
  - (Feature 026) The production environment does not start when `AllowedHosts` is empty or contains `*`, or when the Data Protection key folder is not usable. The security settings (lockout, request limits, session times, trusted proxies) are checked at the start; a zero, negative or out of range value stops the start. The responses of `/api` have `X-Content-Type-Options`, `Referrer-Policy`, `Content-Security-Policy` and `X-Frame-Options`.
  - (Feature 026) `X-Forwarded-For` and `X-Forwarded-Proto` are trusted only from the proxies and networks listed in `ForwardedHeaders`; with empty lists nothing is trusted.
- **Remaining limitation:** `AllowedHosts` is `*` in `appsettings.json` for development (production refuses it). The production origin and host names, the headers of the web pages (CSP, HSTS, `Referrer-Policy: strict-origin-when-cross-origin`) and the restriction of `/api/health/ready` to the internal network are set by the deployment (feature 027: `deploy/web/Caddyfile`, `deploy/docker-compose.yml`); the checks on the real server are listed in `docs/deployment.md` (section 11).
- **Verification:** `GetOpenApiDocument_InProduction_ReturnsNotFound`, `ProductionConfigurationCheckTests`, `SecuritySettingsTests`, `ForwardedHeadersTests`, `HealthAndConfigurationTests`, cookie flag assertions in `LoginEndpointTests` and `SessionTimeTests`, `git ls-files | grep -i "env\|secret\|appsettings"` shows only `.env.example` and `appsettings.json`.

### 3.3 Software Supply Chain Failures
- **Risk:** known vulnerabilities, outdated or unnecessary packages.
- **Application area:** `backend/**/*.csproj`, `frontend/package.json`, `frontend/package-lock.json`.
- **Existing protection:**
  - On 2026-10-18 `dotnet list package --vulnerable --include-transitive` reported no vulnerable packages in `Project.Api`, `Project.UnitTests` and `Project.IntegrationTests`.
  - On the same date `npm audit` reported 0 vulnerabilities.
  - `System.Security.Cryptography.Pkcs` was raised to a patched version (commit `fix(backend): update System.Security.Cryptography.Pkcs to a patched version`).
  - The frontend has only three runtime dependencies (`react`, `react-dom`, `react-router-dom`); `package-lock.json` is committed.
  - AutoMapper is not added because the current mappings are trivial.
  - The packages added by feature 023 (`Microsoft.AspNetCore.OpenApi`, `Scalar.AspNetCore`) are documented in its plan.
- **Remaining limitation:** the scan is run by hand; CI does not run it. NuGet has no lock file.
- **Verification:** the two commands above; the build and tests pass without the removed or unused packages.

### 3.4 Cryptographic Failures
- **Risk:** passwords stored in plain text or with a weak algorithm; traffic and cookies readable on the network.
- **Application area:** ASP.NET Core Identity, cookie authentication.
- **Existing protection:** passwords are hashed by the ASP.NET Core Identity password hasher; there is no custom cryptography. The cookie is protected by ASP.NET Core Data Protection and sent only over HTTPS (`Secure`).
- **Existing protection (feature 026):** the Data Protection keys are stored in the folder `DataProtection:KeysPath` with a fixed application name; the production environment does not start without a usable folder, and a restart with the same folder keeps the sessions valid.
- **Remaining limitation:** the keys are not encrypted at rest. The folder is the volume `api-keys` (owner `app`, mode 700, feature 027); the database backup is encrypted with `rclone crypt` (`docs/deployment.md`); the keys themselves are not backed up (their loss only ends the sessions).
- **Verification:** code review (`ServiceCollectionExtensions.cs`, `AuthenticationCookieExtensions.cs`); no password column other than Identity's `PasswordHash`.

### 3.5 Injection
- **Risk:** SQL injection or command injection through user input.
- **Application area:** all data access.
- **Existing protection:** all queries use Entity Framework Core and Identity (parameterized). The code has no `FromSql`, `ExecuteSql` or raw SQL concatenation and starts no processes.
- **Remaining limitation:** features that search or filter (for example GBIF parameters in feature 010) must validate values before they are used in queries and in calls to the external API.
- **Verification:** `grep -rn "FromSql\|ExecuteSql\|SqlQuery\|Process.Start" backend/src` returns nothing.

### 3.6 Insecure Design
- **Risk:** missing rules that cannot be fixed by code review later.
- **Application area:** requirements, specifications, plans.
- **Existing protection:** requirements are written before the code (`docs/requirements.md`, `specs/`). Roles are limited at registration. The antiforgery token is required for unsafe requests of endpoints that use the session. Protection of protected species locations and the separation of confirmed GBIF data from student data are specified for features 010 and 013.
- **Remaining limitation:** those two rules and the photo metadata removal (feature 015) are specified but not implemented. Each must have an automated test. `POST /api/auth/register` and `POST /api/auth/login` are explicitly exempt from the antiforgery check (`[IgnoreAntiforgeryToken]`), so login CSRF is an accepted risk, recorded in `specs/002-login/research.md`; the control covers only the endpoints that use the session.
- **Verification:** the "tests" part of each `plan.md`.

### 3.7 Authentication Failures
- **Risk:** weak passwords, brute force attacks, sessions that do not end, information leakage in error messages.
- **Application area:** `LoginService`, `RegistrationService`, `AuthController`, cookie settings.
- **Existing protection:**
  - Identity is used; no custom authentication.
  - Unknown e-mail and wrong password return the same `401 InvalidCredentials`.
  - A blocked account is revealed only after a correct password (`403 AccountBlocked`).
  - The session is a cookie that is `HttpOnly`, `Secure` and `SameSite=Lax`, with a 15-minute sliding expiration and a limit of 2 hours after the login (feature 026).
  - Logout removes the cookie and updates the security stamp of the user; the next protected request returns 401.
  - The password length is 8–128 characters; the login e-mail is limited to 254 and the password to 128 characters.
  - (Feature 026) Five wrong passwords lock the account for 15 minutes (Identity lockout). The answer of a locked account is the same `401 InvalidCredentials`; the real reason is only in the action log (`Login.LockedOut`). Login, registration and class join have separate request limits per client address (`429` with `Retry-After`).
  - (Feature 027) The BETA registration needs an invitation code (`Registration:InviteCode`) and an adult confirmation. The server compares the code in constant time, does not write it to a log or a response, and closes the registration in Production when the code is not set.
  - (Feature 026) The standard Identity security stamp validation was found overwritten by the cookie events of the application, so it did not run. It is restored: the cookie is checked every 5 minutes, together with the absolute time limit.
- **Remaining limitation:**
  - An attacker who knows an e-mail can lock the account for 15 minutes with wrong passwords; the request limit slows this down. There is no unlock by e-mail.
  - The password rule checks only length (as required by the specification), not complexity or a list of leaked passwords.
  - A request for an unknown e-mail can be faster than for a known one (timing difference). It is accepted, because the registration already shows that an e-mail exists (`409`).
  - The inactivity time is not exact: a gap of less than 10 minutes between requests always keeps the session, a gap of more than 15 minutes always ends it, and a gap from 10 to 15 minutes depends on the last renewal of the cookie.
  - After a logout a copy of the cookie can still work until the next security stamp check (at most 5 minutes). When the update of the stamp fails, the failure is logged and the copy can stay valid until its inactivity or absolute end. A blocked account ends its sessions only when the block action updates the stamp (feature 021).
  - The request limits are counted in the memory of one process and per client address; behind a proxy the address is correct only when the proxy is listed.
  - One shared invitation code can be passed on; it is not a proof of identity or of age. The comparison hides the content of the code but not its length. A leaked code is replaced by editing `deploy/.env` (`docs/deployment.md`, section 13).
- **Verification:** `RegistrationGateTests`, `RegistrationInviteTests`, `LoginEndpointTests` (wrong password, blocked user, cookie flags, logout, session expiry after 14 and 16 minutes), `LoginLockoutEndpointTests`, `LoginLockoutTests`, `RequestLimitTests`, `SessionTimeTests`, `SecurityStampTests`, `LoginContractTests`, `AuthMeEndpointTests`.

### 3.8 Software or Data Integrity Failures
- **Risk:** unreviewed or unverified code reaches `main`.
- **Application area:** GitHub repository and CI.
- **Existing protection:** the ruleset "Apsaugoti main" requires a Pull Request and the checks `build-and-test` and `lint-test-build`. Every Pull Request has a separate AI review recorded in its description. EF Core migrations are committed. `package-lock.json` is committed.
- **Remaining limitation:** no required human reviewer (single developer project); no signed commits.
- **Verification:** the GitHub ruleset and the history of Pull Requests #10–#14.

### 3.9 Security Logging and Alerting Failures
- **Risk:** attacks cannot be investigated, or logs leak secrets.
- **Application area:** `LoginService`, `ActionLogWriter`, `GlobalExceptionHandler`.
- **Existing protection:** `ILogger<T>` is used. Login success, login failure and logout are logged and saved in the `ActionLogs` table with a user id and time. Logs contain no passwords or e-mail addresses. Unhandled exceptions are logged with `LogError`.
- **Existing protection (feature 026):** a locked account is written as `Login.LockedOut`, and a `403` is written as `Access.Denied` with the user id and time only, at most once per user per minute.
- **Remaining limitation:** a `401` is not logged. There is no alerting, and logs are not collected in a central place.
- **Verification:** `ActionLog_RecordsLoginFailedSuccessAndLogout_AndNoPasswordsInLogsOrActionLog` and `RegistrationServiceTests` assert that the password is not in the log; `AccessDeniedAuditTests` check the `403` entries; the `ActionLogs` rows can be read with `SELECT * FROM "ActionLogs"`.

### 3.10 Mishandling of Exceptional Conditions
- **Risk:** stack traces or database details shown to users; unhandled exceptions leave the system in an unknown state.
- **Application area:** `GlobalExceptionHandler`, ProblemDetails responses.
- **Existing protection:** the exception handler writes the error to the log and returns `500` with a generic message. Validation, login, access-denied (role) and CSRF failures return `400`, `401`, `403` or `409` as ProblemDetails with error codes (for example `400 InvalidCsrfToken`, `401 InvalidCredentials`, `403 AccessDenied`). A missing or expired session on a protected endpoint returns `401` as `ValidationProblemDetails` with the error code `Unauthenticated` (feature 026); too many requests return `429 TooManyRequests`.
- **Remaining limitation:** the frontend relies on the status code of a `401`, not on the error code.
- **Verification:** `GlobalExceptionHandlerTests` (the response does not contain the secret detail of the exception).

## 4. Validation of input

Registration (`RegisterRequest`) is validated on the server with data annotations: required fields, e-mail format and length (254), user name 3–30 characters (letters, digits, `_`), password length 8–128, the allowed roles and the length of the invitation code (100); the registration gate then checks the code and the adult confirmation (feature 027). Invalid data returns `400` with error codes instead of an exception. Login (`LoginRequest`) is validated with `[Required]` and length limits (e-mail 254, password 128, error `TooLong`); there is no format check of the e-mail. Features that accept identifiers, query parameters or files must add the same server-side checks (identifier range, file type and size).
**Verification:** `RegisterRequestValidationTests`, `RegistrationEndpointTests`, `LoginContractTests`.

## 5. Summary of remaining limitations

| Limitation | Where it will be handled |
|---|---|
| Ownership checks and negative tests | Features 007, 009, 011, 018, 019, 020 (each feature in its own branch) |
| A locked account can be used to lock a known user for 15 minutes; no unlock by e-mail | Accepted in feature 026 |
| The inactivity time is not exact (between about 10 and 15 minutes) | Accepted in feature 026 |
| A copy of the cookie can work until the next security stamp check after a logout; a blocked account ends its sessions only when the block action updates the stamp | Feature 026 (mechanism), feature 021 (block action) |
| 401 events are not logged | Not planned |
| Login is exempt from the antiforgery check (login CSRF, accepted risk) | Recorded in `specs/002-login/research.md` |
| Production host names, HTTPS certificate, key folder permissions and backup, the headers of the web pages, restriction of `/api/health/ready` | Feature 027 (configuration and scripts); the checks on the real server in the final production test (`docs/deployment.md`, section 11) |
| `X-Robots-Tag: noindex, nofollow` only asks search engines not to index the BETA site; it is not access control | Feature 027; removed at the public launch (`docs/deployment.md`, section 13) |
| Dependency scan is manual | To be added to CI when time allows |
| Photo metadata removal and protected species coordinates | Features 013 and 015 |
