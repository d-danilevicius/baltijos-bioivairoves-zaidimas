# Feature Specification: Deployment

**Feature folder:** `specs/027-deployment`
**Status:** draft
**Related project requirements:** NFR-002, NFR-019; constitution 4.4, 4.5, 6.3, 8
**Related screens:** none (no new screens; `docs/ux.md` does not change)

**Why this feature is needed:** “I want the application to run on a public server over HTTPS, to start again by itself after a restart, to be updated and rolled back in a controlled way, and to have a backup that I have really restored, so that teachers and students can use it safely.” (user story 1). Feature 026 prepared the application (limits, session times, headers of `/api`, key folder); this feature defines how it runs in production.

## User Scenarios and Acceptance Scenarios

### User Story 1 – The public site over HTTPS (Priority: P1)

**User story:** As a user, I want to open the application at one domain over HTTPS, so that the pages and the API work together and my data are protected in transit.

**Independent verification:** On a clean server the documented steps start the application; the site opens over HTTPS and a login works.

**Acceptance scenarios:**

1. **One domain:** **Given** the running deployment, **when** a user opens `https://<domain>/`, **then** the React production build is shown, and the same domain answers `/api/...` requests (no second domain and no second origin).
2. **Static files by Caddy:** **Given** the deployment, **then** the files of the production build are served directly by Caddy; there is no running Node.js or Nginx container for the frontend.
3. **Page addresses:** **Given** a user who opens or reloads an address of a screen (for example `/tasks/…`), **then** Caddy returns the application page, and the application shows the screen or “Puslapis nerastas”; **when** an address `/api` or under `/api/` does not exist (also written with other letter case), **then** the API answers with its own 404 and never with the application page.
4. **HTTPS:** **Given** a request to `http://<domain>/`, **then** it is redirected to HTTPS; the certificate is issued and renewed automatically by Caddy; web pages carry the HSTS header (NFR-002).
5. **Closed ports:** **Given** the server, **then** from the internet only ports 80 and 443 (and the SSH port) answer; the ports of the API and PostgreSQL are not published, and the PostgreSQL container has no access to the internet.
6. **GBIF:** **Given** the running API container, **then** it can reach the external GBIF API.
7. **Same origin:** **Given** the production configuration, **then** the frontend calls the API on the same domain and CORS is not needed; a request with a foreign `Origin` (also the old development origin `http://localhost:5173`) receives no CORS permission headers; the development setup (Vite proxy and the local API) still works.

### User Story 2 – Safe production configuration (Priority: P1)

**User story:** As the owner, I want the containers and the settings to be safe by default, so that a mistake in the configuration does not expose data or secrets.

**Independent verification:** The containers run as described, the secrets are only on the server, and the checks of feature 026 (start rules) accept the configuration.

**Acceptance scenarios:**

1. **Image build:** **Given** the repository, **when** the images are built, **then** the API image is built in several stages (build and runtime separately), the files that are not needed are excluded with `.dockerignore`, and the frontend production build is produced in a build stage and delivered to Caddy.
2. **Not root:** **Given** the running API container, **then** the application process does not run as root.
3. **Persistent data:** **Given** the deployment, **then** PostgreSQL data, Data Protection keys and Caddy certificates are on persistent volumes; **when** the containers are recreated or the server restarts, **then** the data, the keys (sessions stay valid until their time ends) and the certificates are kept; the key folder is writable by the non-root user of the API and not by other users.
4. **Production settings:** **Given** the deployment, **then** the API runs in the Production environment with `AllowedHosts` set to the domain, the proxy trusted by `ForwardedHeaders` set to the fixed address of Caddy (not a wide network), `DataProtection:KeysPath` set to the key volume, and the allowed CORS origins empty by default.
5. **Secrets:** **Given** the repository, **then** it contains only configuration templates with placeholders; the real domain, server address, passwords and keys exist only in the settings files on the server, readable only by their owner.
6. **Web page headers:** **Given** a web page response, **then** it has `Content-Security-Policy`, `X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin` and `frame-ancestors` protection; the Content Security Policy still lets the Leaflet map, the OpenStreetMap tiles and the GBIF photos work.
7. **API headers:** **Given** an `/api` response through Caddy, **then** it keeps the four headers of feature 026 unchanged and has no duplicated security headers.
8. **Readiness:** **Given** the public domain, **when** `/api/health/ready` is requested from the internet (also with a trailing slash, other letter case or an extra slash), **then** it is not served; **when** it is requested inside the container network, **then** it answers as in feature 026 (used by the container health checks).
9. **Logs:** **Given** the running containers, **then** the Docker logs are rotated with a size limit, so that they do not fill the disk of the server.

### User Story 3 – Controlled first deployment, update, restart and rollback (Priority: P1)

**User story:** As the owner, I want a separate procedure for the first deployment and for updating the running application, and a way back to the previous version, so that a faulty version does not damage the data or stop the service for long.

**Independent verification:** The first deployment is made on a clean server; then a new version with a migration is deployed with the update procedure; then the rollback steps are performed.

**Acceptance scenarios:**

1. **First deployment:** **Given** a clean server, **then** the documentation has a separate procedure for the first deployment (create the settings, start the database, run the migrations, start the API and Caddy, check).
2. **Update of the running application:** **Given** a running application, **when** a new version is deployed, **then** the update procedure stops the old API, makes a database backup, runs the migrations and only then starts the new API; the documentation has this procedure separately from the first deployment.
3. **Failed migration:** **Given** a migration that fails, **then** the new API is not started and the incompatible version is not started automatically; the documentation tells the owner to check the database and to start the previous version or to restore the backup made before the migrations.
4. **Same version of the code:** **Given** an update, **then** the migration step and the API are built from the same version of the code; the update stops when this cannot be confirmed (for example uncommitted changes or different versions of the two images).
5. **Order of startup:** **Given** a start of the whole deployment, **then** PostgreSQL is ready before the migration step, and the migration step is finished before the API starts.
6. **Automatic start:** **Given** a restart of the server, **then** Docker and all containers start by themselves and the site works again without a manual command.
7. **Rollback procedure:** **Given** a faulty version, **then** the documentation describes how to start the previous image version; **when** the database was changed by a migration that the previous version cannot use, **then** it describes restoring the database from the backup made before the migrations.

### User Story 4 – Backups and a real restore (Priority: P1)

**User story:** As the owner, I want automatic encrypted backups outside the server and a restore that has been tried, so that the data survive the loss of the server.

**Independent verification:** A backup file made by the automatic job is decrypted and restored into a separate empty database and the data are present.

**Acceptance scenarios:**

1. **Daily and weekly backups:** **Given** the deployment, **then** a backup of the PostgreSQL database is made automatically every day (NFR-019) and one of them every week is kept as a weekly backup.
2. **Backup before the migrations:** **Given** an update, **then** an additional backup is made before the migrations run, and the update stops when this backup cannot be made.
3. **Outside the server and encrypted:** **Given** a made backup, **then** it is copied to a place outside the VPS and is encrypted with `rclone crypt` before it leaves the server; a copy that exists only on the VPS does not count.
4. **Retention:** **Given** the stored backups, **then** the daily backups are kept for 7 days (NFR-019) and the weekly backups for 4 weeks; older ones are removed by the same procedure.
5. **Keys and the configuration:** **Given** the `rclone` configuration and the encryption passwords, **then** they are not in Git, the configuration file on the server is readable only by its owner, and a copy of the passwords is kept outside the server and outside the backup storage; without them the backups cannot be read.
6. **Failure is visible:** **Given** a backup or a copy that fails, **then** the failure is written to the log with the date; backup files are never added to Git.
7. **Restore test:** **Given** a real encrypted backup file, **when** the documented restore steps are performed (copy, decrypt with the saved passwords, restore) into a separate empty database, **then** the data (users, classes, tasks, submissions) are present, and the running database is not touched; the date and the result of the test are written in the documentation.

### User Story 5 – The server is protected (Priority: P2)

**User story:** As the owner, I want the server itself to be protected, so that the application is not the only barrier.

**Independent verification:** The server checklist in the documentation is completed and every item is marked with the date.

**Acceptance scenarios:**

1. **SSH:** **Given** the server, **then** the login is only with SSH keys; password login and root login are switched off.
2. **Firewall:** **Given** the server, **then** the firewall allows only the SSH port, 80 and 443.
3. **Updates:** **Given** the server, **then** security updates of Ubuntu are installed automatically.
4. **Files with secrets:** **Given** the settings files with secrets, **then** they are readable only by their owner and are not inside a folder that Caddy serves.
5. **Not root for work:** **Given** the application, **then** it is started and updated by a normal user, not by root; the user is not in the `docker` group and runs the Docker commands with `sudo`.

### User Story 6 – Deployment checks and the security checks left from feature 026 (Priority: P2)

**User story:** As the owner, I want a short repeatable check after every deployment and a list of the security checks that could only be made on a real server.

**Independent verification:** The check runs and reports passed or failed for every item.

**Acceptance scenarios:**

1. **Minimal checks:** **Given** a finished deployment, **when** the documented check is run, **then** it verifies: HTTPS answers and HTTP is redirected; `/api/health` answers 200; `/api/health/ready` is not served publicly; an application address (for example `/login`) returns the page; the addresses `/api`, `/api/unknown` and the same in another letter case do not return the application page; the readiness variants are not served; the web page and `/api` headers are present; the API and PostgreSQL ports are not reachable from outside; the API can reach GBIF and PostgreSQL cannot reach the internet; the key folder belongs to the non-root user of the API; the log rotation is set; the database and API containers are healthy, the web container is running, and the migration step finished successfully.
2. **Checks left from feature 026:** **Given** the documentation, **then** it lists the security checks of feature 026 that need the real HTTPS server and a real proxy, with the expected result of each (see FR-019); they are carried out in the final production test, which is separate from this feature.
3. **Map and photos:** **Given** the public site, **then** the check of the Content Security Policy goes through the existing screens (home, registration, login, profile, class list and class information, task creation with the location map, task list, task with its help and a GBIF photo, the confirmation dialog), loads the OpenStreetMap tiles, and the browser console shows no policy violation; `'unsafe-inline'` is not used unless a violation is shown and the need is recorded.

## Edge Cases

- The domain and the server address are not confirmed yet: the repository has templates with placeholders such as `example.com`; nothing breaks when the real values are written on the server.
- Caddy cannot get a certificate (for example the domain does not point to the server yet): the site is not served over HTTPS and the documentation says where to read the reason in the Caddy log.
- The key volume is empty after a restore of only the database: users have to log in again; this is not a data loss.
- The migration step runs twice (a repeated deployment): the second run does nothing, because the migrations are already applied.
- The migration fails in the middle of an update: the old API stays stopped and the new API is not started; the owner decides between starting the previous version (when the database was not changed) and restoring the backup made before the migrations.
- The backup runs while the application is in use: the backup is a consistent database dump and does not stop the application.
- A new version changes a setting name: the Production start rules of feature 026 stop the API with a message that names the setting.
- Student photos (feature 015) do not exist yet; when they are added, the Content Security Policy and the backup contents must be reviewed in that feature.

## Requirements

### Functional Requirements

- **FR-001:** Caddy MUST serve the production build of the React application directly and MUST pass `/api` requests to the API; there MUST NOT be a separate running Node.js or Nginx container for the frontend.
- **FR-002:** The frontend and the API MUST use the same domain; for unknown addresses outside `/api` Caddy MUST return the application page, and every address `/api` or under `/api/` (in any letter case) MUST be passed to the API and MUST NOT return the application page.
- **FR-003:** Only Caddy MAY publish ports (80 and 443); the ports of the API and PostgreSQL MUST NOT be published, the PostgreSQL container MUST NOT have access to the internet, and the API container MUST have access to the external GBIF API (NFR-002).
- **FR-004:** HTTP MUST be redirected to HTTPS; the certificate MUST be issued and renewed automatically; web pages MUST have the HSTS header (NFR-002, constitution 4.5).
- **FR-005:** Web page responses MUST have `Content-Security-Policy`, `X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin` and protection against framing; the Content Security Policy MUST allow only the own domain, the OpenStreetMap tile server and the GBIF photo hosts of the setting `Gbif:PhotoHosts`, and MUST NOT break the Leaflet map, the tiles or the GBIF photos.
- **FR-006:** The four `/api` headers of feature 026 MUST pass through Caddy unchanged and MUST NOT be duplicated.
- **FR-007:** `/api/health/ready` MUST NOT be served on the public domain (the rule MUST be applied before the general `/api` route and MUST cover a trailing slash, other letter case and an extra slash) and MUST stay available inside the container network for the health checks.
- **FR-008:** The API MUST run in the Production environment with `AllowedHosts` set to the domain, `ForwardedHeaders` set to the fixed address of Caddy (when a network is used, it MUST be narrow and contain only the containers that need it), `DataProtection:KeysPath` set to the key volume; the allowed CORS origins MUST be empty by default and MUST be added only for a real need (constitution 4.5, 6.3); Production and Development behaviour MUST both be checked.
- **FR-009:** The real domain, server address, passwords and keys MUST NOT be in Git; the repository MUST contain only templates with placeholders, and the settings files with secrets on the server MUST be readable only by their owner (constitution 4.4).
- **FR-010:** The API image MUST be built in several stages and MUST have a `.dockerignore`; the application process MUST NOT run as root; the frontend production build MUST be produced in a build stage and delivered to Caddy.
- **FR-011:** PostgreSQL data, Data Protection keys and Caddy certificates MUST be on persistent volumes; the key folder MUST be writable by the non-root user of the API and MUST NOT be readable by other users.
- **FR-012:** The EF Core migrations MUST run in a separate controlled step; when the application is updated, the old API MUST be stopped and a backup made before the migrations run, and the new API MUST start only after the migrations have succeeded; when the step fails, the new API MUST NOT be started automatically. The migration step and the API MUST be built from the same version of the code.
- **FR-013:** The containers MUST start automatically after a server restart, and the startup order MUST be: PostgreSQL ready, migrations finished, API started. Docker Compose itself guarantees only `db` → `api` (the health check of `db`); the order of the migrations is kept by the deployment procedure and `update.sh` (the migration step runs before the API is started).
- **FR-014:** The server MUST use SSH keys only (no password login, no root login), a firewall that allows only SSH, 80 and 443, and automatic security updates; the application MUST be started and updated by a normal user that is not in the `docker` group (membership gives the rights of root) and runs the Docker commands with `sudo`.
- **FR-015:** A backup of the PostgreSQL database MUST be made automatically every day, a weekly backup MUST be kept, and an additional backup MUST be made before the migrations of an update; every backup MUST be encrypted with `rclone crypt` and copied outside the VPS; the daily backups MUST be kept for 7 days (NFR-019) and the weekly backups for 4 weeks; the `rclone` configuration and the encryption passwords MUST NOT be in Git, the configuration file MUST be readable only by its owner and a copy of the passwords MUST be kept outside the server and outside the backup storage; a failure MUST be written to the log, and backup files MUST NOT be added to Git.
- **FR-016:** A restore from a real encrypted backup file MUST be performed at least once into a separate database, MUST be repeatable by the documented steps, and its date and result MUST be written in the documentation (NFR-019).
- **FR-017:** The documentation MUST describe the first deployment and the update of the running application as two separate procedures, and the rollback to the previous version, including the restore of the database from the backup made before the migrations when a migration is not compatible with the previous version.
- **FR-018:** A repeatable deployment check MUST verify the items of user story 6, scenario 1, and report passed or failed for each of them.
- **FR-019:** The documentation MUST list the security checks left from feature 026 with the expected result of each, to be carried out on the real HTTPS server:
  - the session cookie has `HttpOnly`, `Secure`, `SameSite=Lax` and no `Domain`;
  - a forged `X-Forwarded-For` or `X-Forwarded-Proto` from the internet is not trusted, and the request limits count the real client address, not the address of Caddy;
  - five wrong passwords lock the account for 15 minutes and the answer stays the same `401`; too many requests return `429` with `Retry-After`;
  - the session ends after 15 minutes of inactivity and 2 hours after the login;
  - after the API container is restarted, the sessions stay valid;
  - the headers of web pages and of `/api` and the HSTS header are present;
  - `/api/health/ready` is not served publicly;
  - a request with another `Host` is rejected;
  - the key folder is not readable by other users;
  - the API and PostgreSQL ports are closed from outside;
  - a request with a foreign `Origin` gets no CORS permission headers.
- **FR-020:** README (section “Deployment”), `docs/architecture.md` (feature 027 in the list), `docs/security-review.md` (the row “Production host names, HTTPS certificate, key folder permissions and backup, the headers of the web pages, restriction of `/api/health/ready`”) and a deployment document in `docs/` MUST be updated in the same change (constitution 6.2).
- **FR-021:** The Docker logs of every container MUST be rotated with a size limit.

### Key Entities

No new database entity and no migration. The deployment consists of: Caddy (static files, HTTPS, proxy), the API container, the PostgreSQL container, the migration step, the backup job, and three persistent volumes (database, Data Protection keys, Caddy certificates).

### Validation Rules

No new input validation. The Production start rules and the setting ranges of feature 026 (`ProductionConfigurationCheck`, `SecuritySettingsValidator`) are used as they are.

## Success Criteria

- **SC-001:** On a clean Ubuntu 24.04 server, a person who follows only the documentation gets the application running over HTTPS on one domain.
- **SC-002:** After a server restart and after the containers are recreated, the site works without a manual command and the data, keys and certificates are kept.
- **SC-003:** A real backup file is restored into an empty database and the application works with it; the date and the result are recorded.
- **SC-004:** The deployment check reports passed for every item, and the security checks left from feature 026 are listed with their expected results.

## Clarifications

- Q: What is the planned infrastructure? → A: Approved by the user: Hostinger KVM 2 (2 vCPU, 8 GB RAM, 100 GB NVMe), Ubuntu 24.04 LTS, server location Lithuania, Docker Compose, Caddy, PostgreSQL 17.
- Q: How is the frontend served? → A: Approved by the user: the React production build is served directly by Caddy; no separate Node.js or Nginx frontend container.
- Q: Which ports and domains? → A: Approved by the user: the ports of the API and PostgreSQL are not published; the frontend and the API use the same domain; CORS permissions in production only when really needed.
- Q: Which container rules? → A: Approved by the user: Docker multi-stage build, `.dockerignore`, the API runs as a non-root user.
- Q: Which data are persistent? → A: Approved by the user: persistent volumes for PostgreSQL data, Data Protection keys and Caddy certificates.
- Q: How are migrations applied? → A: Approved by the user: a controlled EF Core migration step before the new API version starts.
- Q: What happens after a server restart? → A: Approved by the user: the containers start automatically.
- Q: Which server protections? → A: Approved by the user: SSH keys, firewall, server updates, permissions of the settings files with secrets.
- Q: What about backups? → A: Approved by the user: automatic backups outside the VPS, a retention policy and a real restore test. The retention is at least the last 7 daily backups (NFR-019).
- Q: What about the Content Security Policy? → A: Approved by the user: it must not break the Leaflet map, the OpenStreetMap tiles and the GBIF photos; this is checked.
- Q: What is documented for updates? → A: Approved by the user: the update and the rollback to the previous version.
- Q: What about the checks left from feature 026? → A: Approved by the user: the list is included (FR-019); the final production test is made separately after the deployment, and this feature has only the minimal deployment checks.
- Q: What if the real domain and the server address are not confirmed? → A: Approved by the user: configuration templates are used; secrets are not committed.
- Q: Which components are not used? → A: Approved by the user: no Kubernetes, no additional reverse proxy, no Redis and no other components that are not needed (KISS, YAGNI).
- Q: How are the backups encrypted, and how long are they kept? → A: Approved by the user: `rclone crypt`; daily backups 7 days, weekly backups 4 weeks, an additional backup before the migrations; the restore is tested into a separate database; the encryption keys and the `rclone` configuration are stored securely (not in Git, a copy outside the server).
- Q: Which storage is the target of the backups? → A: Not named; the plan uses a placeholder `rclone` remote until the user confirms it (templates only, as for the domain).
- Q: How is an update done? → A: Approved by the user: separate documented procedures for the first deployment and for the update; the update stops the old API, makes a backup, runs the migrations and does not start an incompatible API automatically; the migration step and the API come from the same version of the code.
- Q: Which networks and addresses? → A: Approved by the user: the API trusts the concrete address of Caddy (or a narrow isolated network); the API reaches GBIF and PostgreSQL is not reachable from the internet; the volume permissions of the key folder are checked; the readiness block comes before the general `/api` route; non-existing API routes never return `index.html`; the Content Security Policy is checked with Leaflet, OpenStreetMap, GBIF photos and the existing components and does not use `'unsafe-inline'` without a recorded need; Docker logs are rotated; the CORS change is checked in Production and in Development.

## Assumptions

- The domain name will point to the server before Caddy is asked for a certificate.
- One server is enough for the expected load (NFR-017 is checked separately before the final presentation).
- The deployment is updated by hand with the documented steps; an automatic deployment from GitHub is not part of this feature.
- The Data Protection keys, the database and the certificates are on the same server; the backup covers the database (the keys can be recreated, which only ends the sessions).
- Downtime during an update is accepted (the old API is stopped before the migrations); zero-downtime deployment is not needed.

## Dependencies

- Feature 026 (production readiness): the settings, the Production start rules, `/api/health/ready`, the headers of `/api`, the key folder.
- Features 010 and 025 (GBIF): the OpenStreetMap map (Leaflet) and the GBIF photo hosts (`Gbif:PhotoHosts`) that the Content Security Policy must allow.
- Feature 023 (OpenAPI documentation): the API documentation stays closed in Production.

## Scope Boundaries

**In scope:**
- Docker Compose deployment with Caddy, the API, PostgreSQL and the migration step; the images, volumes, networks, log rotation and restart policy.
- Caddy configuration: static files, HTTPS, HSTS, web page headers, the proxy to the API, restriction of `/api/health/ready`.
- Configuration templates and the rules for secrets.
- Server protection steps (SSH keys, firewall, updates, file permissions) as a documented checklist.
- Automatic encrypted backups outside the VPS (daily, weekly and before the migrations), retention and a real restore test.
- The first deployment, the update and the rollback as documented procedures, the minimal deployment check and the list of the security checks left from feature 026.
- Updates of README and the documents listed in FR-020.
- The default CORS setting (empty list) and its tests.

**Out of scope:**
- The final production test on the public domain (separate, after the deployment) and the load test (NFR-017).
- Kubernetes, an additional reverse proxy, Redis, monitoring and alerting systems, a separate frontend server.
- Automatic deployment from GitHub (CI/CD) and zero-downtime deployment.
- New application features, new screens and database changes.
- Student photo upload and its storage (feature 015).
