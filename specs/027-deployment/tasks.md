# Tasks: Deployment

**Specification:** `specs/027-deployment/spec.md`
**Plan:** `specs/027-deployment/plan.md`
**Depends on features:** 001-registration, 010-gbif-task-generation, 023-openapi-documentation, 025-gbif-help, 026-production-readiness
**Tags:** `[US1]` = User Story 1 (the public site over HTTPS); `[US2]` = User Story 2 (safe production configuration); `[US3]` = User Story 3 (first deployment, update, restart, rollback); `[US4]` = User Story 4 (backups and a real restore); `[US5]` = User Story 5 (the server is protected); `[US7]` = User Story 7 (BETA release for invited adult testers); `[US6]` = User Story 6 (deployment checks and the checks left from feature 026)

Do the tasks in order. Each phase depends on the previous one. Tests and checks are written before the implementation. Paths in `Api/`, `Integ/` mean `backend/src/Project.Api/` and `backend/tests/Project.IntegrationTests/`; `deploy/` is the new folder of the deployment files. Nothing is committed, pushed or merged by the AI; the Pull Request is opened only with the permission of the user.

## Data

- [x] T001 Confirm that no migration and no entity change is needed (the deployment does not change the schema) – `Api/Migrations/ApplicationDbContextModelSnapshot.cs` stays unchanged

## Tests (written first) (depends on: Data)

- [x] T002 [US1] [US2] Integration tests for CORS: Production with the default configuration (a request from `https://evil.example` and from `http://localhost:5173` gets no CORS header); Production with `Cors:AllowedOrigins:0` set (that origin gets the CORS headers); Development with the default configuration (a request from `http://localhost:5173` is processed with status 200 and has no CORS header) – `Integ/Security/CorsTests.cs`
- [x] T003 [US6] Write the deployment check before the files that it checks: HTTP → HTTPS redirect; `/api/health` 200; `/api/health/ready` and its variants (`/api/health/ready/`, `/API/HEALTH/READY`, `//api/health/ready`, `/api/./health/ready`) are not served; `/login` returns the page; `/api`, `/api/unknown` and `/API/unknown` return no `text/html`; the web page and `/api` headers; a foreign `Origin` gets no CORS header; only ports 22, 80 and 443 listen on the server; `db` cannot reach the internet and `api` can reach GBIF; `/keys` is owned by a non-root user and is writable; the log rotation is set; all containers are healthy – `deploy/check-deployment.sh`

## Implementation (depends on: Tests)

- [x] T004 [US1] [US2] Make `Cors:AllowedOrigins` an empty list by default (the development frontend uses the Vite proxy) – `Api/appsettings.json`
- [x] T005 [US2] Add `.dockerignore` for the build context – `.dockerignore`
- [x] T006 [US2] [US3] Write the API Dockerfile: stage `build` (publish and the migration bundle from the same sources), final stages `migrate` and `api` (non-root user `app`, `/keys` owned by `app`, `curl` for the health check, label `app.version` from `APP_VERSION`) – `deploy/api/Dockerfile`
- [x] T007 [US1] [US2] Write the web Dockerfile: the build stage of the React application (without `VITE_API_URL`) and the Caddy stage that contains the build and the `Caddyfile` – `deploy/web/Dockerfile`
- [x] T008 [US1] [US2] [US6] Write the Caddyfile: HTTPS and redirect; rules in the order readiness block (`/api/health/ready*` → 404), `/api` and `/api/*` → API, static files with `try_files {path} /index.html`; web page headers (HSTS, Content Security Policy without `'unsafe-inline'`, `nosniff`, `Referrer-Policy: strict-origin-when-cross-origin`, `frame-ancestors`) – `deploy/web/Caddyfile`
- [x] T009 [US1] [US2] [US3] Write the Compose file: services `db`, `migrate`, `api`, `web`; volumes `db-data`, `api-keys`, `caddy-data`; networks `backend` (internal) and `edge` (fixed address of Caddy); restart policies; health checks; only `web` publishes ports; the same log rotation for every service; the settings of the API (`AllowedHosts`, `ForwardedHeaders__KnownProxies__0`, `DataProtection__KeysPath`, `Gbif__PhotoHosts__0`) – `deploy/docker-compose.yml`
- [x] T010 [US2] Write the template of the settings with placeholders only (`DOMAIN`, `EDGE_SUBNET`, `CADDY_IP`, `POSTGRES_*`, `PHOTO_HOST`, `APP_VERSION`, `BACKUP_REMOTE`) – `deploy/.env.example`
- [x] T011 [US4] Write the backup script for the kinds `daily`, `weekly` and `pre-migration` (dump, copy to the `rclone crypt` remote, retention 8, 29 and 29 days, dated log line, non-zero exit on any failure; old backups are removed only after the new backup has been created and transferred successfully) – `deploy/backup.sh`
- [x] T012 [US4] Write the restore script (a separate database, row counts of the main tables; it protects the production database from an accidental overwrite: it refuses a non-empty database and the name of the production database unless `--replace` is given and the owner confirms by typing the database name) – `deploy/restore.sh`
- [x] T013 [US3] Write the update script (clean working tree, `APP_VERSION` from the commit, build, label comparison of `api` and `migrate`, stop `api`, `backup.sh pre-migration`, migration, start `api` and `web`, check; the migration does not run when the pre-migration backup fails, and `api` is not started when a step fails) – `deploy/update.sh`
- [x] T014 [US3] [US5] Write `docs/deployment.md`, part 1: infrastructure, the server preparation checklist (SSH keys, firewall, automatic updates, normal user, file permissions), the files and templates, the **first deployment** – `docs/deployment.md`
- [x] T015 [US3] [US4] [US6] Write `docs/deployment.md`, part 2: the **update of a running application** (separate section), the rollback, the backups and where the `rclone` configuration and the passwords are kept, the restore test and the table of tests, the deployment check, the security checks left from feature 026 with the expected results (FR-019), troubleshooting – `docs/deployment.md`
- [x] T016 Update README (section “Deployment”, the `Cors:AllowedOrigins` line), `docs/architecture.md` (feature 027 in the list and in the plan summary table) and `docs/security-review.md` (the CORS lines and the row of the deployment items) – `README.md`, `docs/architecture.md`, `docs/security-review.md`

## Verification (depends on: Implementation)

- [x] T017 Run `docker compose -f deploy/docker-compose.yml config`, `caddy validate` for the Caddyfile, and `bash -n` and `shellcheck` for the scripts
- [x] T018 [US1] [US2] [US6] Start the whole stack locally with `DOMAIN=localhost` and run `deploy/check-deployment.sh https://localhost`; every item must pass
- [x] T019 [US2] [US6] Check the Content Security Policy in the browser on the local stack: home, registration, login, profile, class list, class information, task creation with the location map and the OpenStreetMap tiles, task list, a task with its help and a GBIF photo, the confirmation dialog; the console has no policy violation; record in the plan whether any relaxation was needed and why
- [x] T020 [US1] Check the development setup: `npm run dev` with the local API; login, class creation and a task page work through the Vite proxy with no CORS error
- [x] T021 [US2] [US3] Check the restart, the volumes and the failures: `docker compose restart` and a restart of the Docker service (the site works and a login is still valid); a new `api-keys` volume is owned by `app`, other users cannot read it (no permissions for others) and a key file appears; a wrong database password makes the migration fail and `update.sh` does not start the API; different versions of the two images make `update.sh` stop; a failing pre-migration backup stops `update.sh` before the migration; `restore.sh` refuses the production database and a non-empty database without `--replace`; a failed copy outside the server leaves the old backups in place
- [x] T022 [US4] Make the backup and restore test: `backup.sh daily`, `weekly` and `pre-migration` with real local data and a local `rclone crypt` remote; the files are encrypted; read them with a clean `rclone` configuration made from the saved passwords; restore one file into a separate database with `restore.sh`; compare the row counts; check that the retention removes only old files; write the date and the result in `docs/deployment.md`
- [x] T023 Run `dotnet build backend/Project.slnx`, `dotnet test backend/Project.slnx` and the `dotnet format` check; run `npm run lint`, `npm test` and `npm run build` in `frontend/` to confirm that nothing changed there
- [ ] T024 Review `git diff`, confirm that no secret, real domain, real server address, real backup target or password is included in the files or in the Git history of this branch, and prepare the Pull Request text with the separate AI review evidence; the Pull Request is opened only after the user's permission

## BETA addition (user story 7)

Do these tasks before T024; T024 stays the last task (the diff review and the Pull Request text, which must also be updated for this addition). Paths in `FE/` mean `frontend/src/`, `Unit/` means `backend/tests/Project.UnitTests/`.

### Data

- [x] T025 [US7] Check the GBIF `media` fields on a real answer (an observation with a photo from the allowed host): which of `creator`, `rightsHolder` and `license` are filled; write the result in the section “Technical notes of the addition” of the plan – `specs/027-deployment/plan.md`
- [x] T026 [US7] Add the nullable columns `PhotoCreator` and `PhotoRightsHolder` (maximum 200 characters) and the migration `AddObservationPhotoCredit` – `Api/Entities/Observation.cs`, `Api/Data/Configurations/ObservationConfiguration.cs`, `Api/Migrations/`

### Tests (written first) (depends on: Data)

- [x] T027 [US7] Unit tests of the registration gate: open outside Production without a code; closed in Production without a code; correct code and confirmation; wrong, missing and different-case code; no confirmation – `Unit/Registration/RegistrationGateTests.cs`
- [x] T028 [US7] Integration tests of the registration with the code: 201, 400 for a wrong or missing code and for no confirmation; Production without a code closes the registration and an existing user logs in; the answer and the logs do not contain the code; an existing e-mail is not revealed without the code; update the existing registration tests for the new fields – `Integ/Registration/RegistrationInviteTests.cs`
- [x] T029 [US7] Unit tests of the photo credit: `PhotoPolicy` (CC BY and CC BY-NC need a creator, the rights holder does not replace it, CC0 needs none, empty and too long values, `LicenceUrl`), the parser (`creator` and `rightsHolder` read separately) and the help builder (an old record without a creator and with CC BY shows no photo; with CC0 it does) – `Unit/Gbif/`, `Unit/Help/`
- [x] T030 [US7] Integration tests: the GBIF task creation stores the creator and the rights holder; the help answer contains them and the licence link; an observation without a creator and with CC BY has no photo – `Integ/Help/`, `Integ/Gbif/`
- [x] T031 [US7] Frontend tests: the banner and the footer for a visitor and a logged-in user (once); `/about` and `/privacy` are public with their sections and without unfinished fields; the registration form with the two new fields, labels and text errors; the hint card with the creator, the rights holder, the licence link and the source link; `THIRD_PARTY_NOTICES.txt` exists and names Leaflet and React – `FE/tests/PageLayout.test.tsx`, `AboutPage.test.tsx`, `PrivacyPage.test.tsx`, `RegisterPage.test.tsx`, `validateRegistration.test.ts`, `registrationMessage.test.ts`, `HintCard.test.tsx`, `thirdPartyNotices.test.ts`
- [x] T032 [US7] Extend the deployment check before the files that it checks: `X-Robots-Tag` on a web page and on `/api`; `/about` returns the application page; `/THIRD_PARTY_NOTICES.txt` answers 200 with `text/plain` and contains “Leaflet” – `deploy/check-deployment.sh`

### Implementation (depends on: Tests)

- [x] T033 [US7] Add the registration gate: `RegistrationOptions`, `RegistrationGate`, the two new request properties, the call in `RegistrationService` before the conflict checks, the registration in the service collection and `Registration:InviteCode` in the settings – `Api/Services/RegistrationOptions.cs`, `Api/Services/RegistrationGate.cs`, `Api/Services/RegistrationService.cs`, `Api/DTOs/Requests/RegisterRequest.cs`, `Api/Services/ServiceCollectionExtensions.cs`, `Api/appsettings.json`
- [x] T034 [US7] Add the photo credit: read and store `creator` and `rightsHolder` separately, require a creator for CC BY and CC BY-NC in the one rule of `PhotoPolicy`, apply the same rule when a photo is shown, add the licence link and the credit to the help answer; if the work takes too long, approve only CC0 photos and record it – `Api/Integrations/Gbif/GbifPhoto.cs`, `GbifOccurrenceParser.cs`, `Api/Services/Gbif/PhotoPolicy.cs`, `SuitableOccurrence.cs`, `TaskHintBuilder.cs`, `Api/DTOs/Responses/Gbif/HelpPhotoResponse.cs`
- [x] T035 [US7] Add the BETA notice and the footer to the shared layout – `FE/components/betaBanner.tsx`, `FE/components/siteFooter.tsx`, `FE/components/pageLayout.tsx`, `FE/helpers/siteMessage.ts`
- [x] T036 [US7] Add the public pages `/about` (the project presentation) and `/privacy` (the privacy and cookie text with confirmed facts only); the unconfirmed facts and the cookie details are kept in `docs/deployment.md` – `FE/pages/AboutPage.tsx`, `FE/pages/PrivacyPage.tsx`, `FE/components/infoSection.tsx`, `FE/helpers/aboutMessage.ts`, `FE/helpers/privacyMessage.ts`, `FE/app.tsx`
- [x] T037 [US7] Add the invitation code field, the adult confirmation and the link to the testing conditions to the registration form – `FE/pages/RegisterPage.tsx`, `FE/helpers/validateRegistration.ts`, `FE/helpers/registrationMessage.ts`, `FE/api/authApi.ts`, `FE/types/auth.ts`
- [x] T038 [US7] Show the creator, the rights holder, the licence link and the source link in the hint card – `FE/types/help.ts`, `FE/helpers/helpMessage.ts`, `FE/components/hintCard.tsx`
- [x] T039 [US7] Write “© OpenStreetMap contributors” in the map attribution; ask the user for the origin and licence of `background-muted.jpg` and, when they are not confirmed, replace it with a plain CSS background and remove the image – `FE/components/locationMap.tsx`, `FE/styles.css`, `FE/assets/background-muted.jpg`
- [x] T040 [US7] Make `THIRD_PARTY_NOTICES.txt` once with a one-time tool (licence names and required texts of the browser libraries, licence names of the server libraries, each checked in its package) and link it from `/about` – `frontend/public/THIRD_PARTY_NOTICES.txt`
- [x] T041 [US7] Add `X-Robots-Tag: noindex, nofollow` to the Caddyfile, `Registration__InviteCode: ${REGISTRATION_INVITE_CODE:-}` to the Compose file and the placeholder to the settings template – `deploy/web/Caddyfile`, `deploy/docker-compose.yml`, `deploy/.env.example`
- [x] T042 [US7] Update `docs/deployment.md` (the invitation code, removing `X-Robots-Tag`, the notices file, the list “Before the public launch”), README, `docs/architecture.md`, `docs/security-review.md`, and the specification of feature 025 and VT-032 in `docs/requirements.md` – `docs/`, `README.md`, `specs/025-gbif-help/spec.md`

### Verification (depends on: Implementation)

- [x] T043 [US7] Run `dotnet build` and `dotnet test backend/Project.slnx`, the `dotnet format` check, `npm run lint`, `npm test` and `npm run build`, `docker compose config`, `caddy validate`, `bash -n` and `shellcheck`
- [x] T044 [US7] Start the stack locally and run `deploy/check-deployment.sh`; check the registration with the correct and the wrong code, the banner, the footer, `/about`, `/privacy`, the Content Security Policy in the browser with a photo credit, and `/THIRD_PARTY_NOTICES.txt` served by Caddy
- [ ] T045 [US7] On the test server: `update.sh`, `curl -I` for `X-Robots-Tag`, the notices file, the registration closed without the code and open with it (by the API request, while the form fields are hidden), and a login of an existing user; record the results in `docs/deployment.md`
- [x] T046 [US7] Hide the invitation code field, the adult confirmation and their note in the registration form while the BETA registration is closed; the server rules stay the same; tests for the hidden form – `FE/helpers/betaRegistration.ts`, `FE/helpers/validateRegistration.ts`, `FE/pages/RegisterPage.tsx`, `FE/tests/RegisterPage.test.tsx`, `FE/tests/validateRegistration.test.ts`
- [x] T047 [US7] Test that `/about` and `/privacy` open for a visitor and for a logged-in user – `FE/tests/PublicRoutes.test.tsx`
