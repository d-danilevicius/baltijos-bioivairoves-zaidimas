# Implementation Plan: Deployment

**Feature:** `specs/027-deployment/spec.md`
**Branch:** `027-deployment`
**Status:** draft
**Depends on features:** 010-gbif-task-generation, 023-openapi-documentation, 025-gbif-help, 026-production-readiness

## Summary

The application runs on one Ubuntu 24.04 server with Docker Compose and four containers: Caddy (HTTPS, the files of the React production build, proxy to `/api`), the API, PostgreSQL 17 and a one-off migration step. Only Caddy publishes ports (80 and 443). The frontend and the API use one domain, so CORS is not needed. Two networks separate the containers: PostgreSQL is only on an internal network without internet access, and the API trusts the fixed address of Caddy. Data (database, Data Protection keys, certificates) are on three named volumes. A script makes encrypted backups (daily, weekly and before the migrations) and copies them outside the server with `rclone crypt`; a restore script restores into a separate database; an update script keeps the order of an update; a check script verifies the deployment. `docs/deployment.md` describes the server preparation, the first deployment, the update, the rollback, the backups and the restore test, and the security checks left from feature 026. The only application change is the default CORS setting.

## Technical Context

- **Server:** Hostinger KVM 2 (2 vCPU, 8 GB RAM, 100 GB NVMe), Ubuntu 24.04 LTS, Lithuania. Docker Engine with the Compose plugin.
- **Images:** `mcr.microsoft.com/dotnet/sdk:10.0` (build), `mcr.microsoft.com/dotnet/aspnet:10.0-noble` (API), `mcr.microsoft.com/dotnet/runtime-deps:10.0-noble` (migration step), `node:22` (frontend build, the same major version as CI), `caddy:2`, `postgres:17` (as in the local `docker-compose.yml`). The `noble` images are used, not Alpine, so that the ICU culture data for Lithuanian texts is present.
- **Libraries:** no new NuGet or npm package. The EF Core tool `dotnet-ef` (version 10.0.0, the same as the EF Core packages) is installed only in the build stage to create the migration bundle; `curl` is installed in the API image for the container health check.
- **Configuration:** environment variables from `deploy/.env` (a template `deploy/.env.example` is in Git). The real domain, server address, passwords and the backup target exist only on the server.
- **Host tools on the server:** `cron`, `rclone`, `ufw`, `unattended-upgrades`, `git`. They are server tools, not project dependencies. `pg_dump` and `pg_restore` run inside the PostgreSQL container.

## Structure and Main Components

### Repository files

- `.dockerignore` (repository root, the build context): excludes `.git`, `node_modules`, `bin`, `obj`, `dist`, `.env*`, `specs`, `docs`, tests and local settings from the images.
- `deploy/api/Dockerfile`: one stage `build` (restore, publish, and the migration bundle made by `dotnet ef migrations bundle --self-contained` from the same sources) and two final stages from it: `migrate` (`runtime-deps`, runs the bundle as the user `app`) and `api` (`aspnet`, creates `/keys` owned by `app`, installs `curl`, `USER app`, listens on port 8080). Both final stages get the label `app.version` from the build argument `APP_VERSION`.
- `deploy/web/Dockerfile`: stage `build` (`npm ci`, `npm run build` without `VITE_API_URL`, so the frontend calls the same origin) and stage `web` (`caddy:2` with the build in `/srv` and the `Caddyfile`).
- `deploy/web/Caddyfile`: site `{$DOMAIN}`; automatic HTTPS and HTTP redirect. Rules in this order: (1) `handle` for `path /api/health/ready*` → `respond 404`; (2) `handle` for `path /api /api/*` → `reverse_proxy api:8080` (headers of the API pass unchanged); (3) the last `handle` serves `/srv` with `try_files {path} /index.html` and the web page headers (`Strict-Transport-Security`, `Content-Security-Policy`, `X-Content-Type-Options`, `Referrer-Policy: strict-origin-when-cross-origin`, `frame-ancestors 'none'`). The Caddy path matcher is case-insensitive; the check script tests the variants.
- `deploy/docker-compose.yml`: services `db`, `migrate`, `api`, `web`; volumes `db-data`, `api-keys`, `caddy-data`; networks `backend` (`internal: true`: `db`, `migrate`, `api`) and `edge` (`web` with the fixed address `${CADDY_IP}`, `api`; subnet `${EDGE_SUBNET}`, a `/29`); `restart: unless-stopped` for `db`, `api`, `web` and `restart: "no"` for `migrate`; health checks for `db` and `api`; no `ports` for `db`, `migrate` and `api`; `web` publishes `80:80` and `443:443`; the same `logging` block (`json-file`, `max-size: 10m`, `max-file: 3`) for every service; `build` of `api` and `migrate` from the same Dockerfile and the same `APP_VERSION`.
- `deploy/.env.example`: placeholders for `DOMAIN`, `EDGE_SUBNET`, `CADDY_IP`, `EDGE_IP_RANGE`, `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`, `PHOTO_HOST`, `APP_VERSION`, `BACKUP_REMOTE`.
- `deploy/backup.sh <daily|weekly|pre-migration>`: `pg_dump` (custom format) inside the `db` container to `${BACKUP_DIR}/<kind>/project-<kind>-<date>.dump`, copy to `${BACKUP_REMOTE}/<kind>/` with `rclone copy` (the remote is a `crypt` remote), removal of local and remote files older than the retention of the kind (daily 8 days, weekly 29 days, pre-migration 29 days; one more day than the promised 7 days and 4 weeks, so that the promised copies always exist), a dated line in the log; stops with a non-zero code on any failure (also when the copy fails).
- `deploy/restore.sh <dump-file> <database-name>`: creates the database, restores the dump with `pg_restore` and prints the number of rows of the main tables; refuses to use a database that is not empty unless `--replace` is given (used only for a rollback of the production database after a confirmation).
- `deploy/update.sh`: the update in a fixed order: stop when the working tree has uncommitted changes; set `APP_VERSION` from the commit; build `api`, `migrate` and `web`; compare the labels `app.version` of the `api` and `migrate` images and stop when they differ; stop `api`; `backup.sh pre-migration` (stops on failure); `run --rm migrate` (stops on failure and leaves `api` stopped); start `api` and `web`; wait for the health check; run `check-deployment.sh`.
- `deploy/check-deployment.sh <address>`: the minimal deployment check (user story 6); passed or failed for each item.
- `docs/deployment.md`: infrastructure, server preparation checklist, files and templates, **first deployment**, **update of a running application** (separate section), rollback, backups (kinds, retention, `rclone crypt`, where the passwords and the configuration are kept), restore test (with the table of tests), the deployment check, the security checks left from feature 026 (table: check, expected result, date and result), troubleshooting (certificate, containers).

### Existing files that change

- `backend/src/Project.Api/appsettings.json`: `Cors:AllowedOrigins` becomes an empty list (`[]`). The development frontend uses the Vite proxy, so it calls the API from the same origin and does not need CORS. An array in an environment variable cannot remove an item of a base array, so the default itself is made empty.
- `README.md`: section “Deployment”, the line of `Cors:AllowedOrigins` in the configuration table.
- `docs/architecture.md`: feature 027 in the list and the plan summary table.
- `docs/security-review.md`: the CORS lines (3.2) and the row of the deployment items in section 5.

### Settings that Compose passes to the API

`ASPNETCORE_ENVIRONMENT=Production`; `ConnectionStrings__Default` (built from the `POSTGRES_*` values, host `db`); `AllowedHosts=${DOMAIN}`; `ForwardedHeaders__KnownProxies__0=${CADDY_IP}`; `DataProtection__KeysPath=/keys`; `Gbif__PhotoHosts__0=${PHOTO_HOST}` (the same value is used by the Content Security Policy in Caddy, so the host is written once). CORS stays empty by default.

## Server Request Changes

No endpoint is added or changed. Caddy routes the requests: `/api/health/ready*` → 404 on the public domain; `/api` and `/api/*` → API; other paths → static files or `index.html`. The container health check calls `http://localhost:8080/api/health/ready` with the header `Host: ${DOMAIN}` (otherwise `AllowedHosts` rejects the request).

## Data Model Changes

None. No migration. The migration step runs the migrations that already exist.

## Testing Plan

- **Integration tests (backend)** – `Integ/Security/CorsTests.cs`:
  - Production environment with the default configuration: a request from `https://evil.example` and from the old development origin `http://localhost:5173` gets no CORS header;
  - Production environment with `Cors:AllowedOrigins:0` set: a request from that origin gets the CORS headers (the setting still works);
  - Development environment with the default configuration: a request from `http://localhost:5173` (the Vite proxy forwards this origin) is processed (status 200) and has no CORS header.
- **Deployment check script (written first, fails until the stack exists):** `deploy/check-deployment.sh` checks: HTTP redirects to HTTPS; `/api/health` 200; `/api/health/ready` and its variants (`/api/health/ready/`, `/API/HEALTH/READY`, `//api/health/ready`, `/api/./health/ready`) are not served; `/login` returns the page; `/api`, `/api/unknown`, `/API/unknown` return no `text/html`; the web page and `/api` headers; a foreign `Origin` gets no CORS header; no listening port other than 22, 80 and 443 on the server; `db` cannot reach the internet and `api` can reach GBIF (`docker compose exec`); `/keys` is owned by a non-root user and is writable; the log rotation is set (`docker inspect`); all containers are healthy.
- **Validation commands:** `docker compose -f deploy/docker-compose.yml config`, `docker run --rm -v <Caddyfile> caddy:2 caddy validate`, `bash -n` and `shellcheck` for the scripts.
- **Local deployment:** the whole stack is started on the developer computer with `DOMAIN=localhost` (Caddy issues a local certificate), then `deploy/check-deployment.sh https://localhost` must report passed for every item.
- **Browser check of the Content Security Policy:** on the local deployment the existing screens are opened (home, registration, login, profile, class list, class information, task creation with the location map, task list, a task with its help and a GBIF photo, the confirmation dialog); the browser console has no policy violation. The policy starts without `'unsafe-inline'`; if a violation is shown, only the narrowest directive is relaxed and the reason is written in the technical notes.
- **Development check:** `npm run dev` with the local API: login, class creation and a task page work through the Vite proxy with no CORS error.
- **Restart and failure checks:** `docker compose restart` and a restart of the Docker service (the site works and a login made before the restart is still valid); a wrong database password makes the `migrate` step fail and the `api` container is not started by `update.sh`; a changed commit between the two images makes `update.sh` stop.
- **Volume permission check:** a new `api-keys` volume is owned by the user `app`; a key file is created after the first request that needs the keys; the API starts (the check of feature 026 writes a test file); a volume that was created as root makes the API stop with the message of feature 026.
- **Backup and restore test:** `backup.sh daily`, `weekly` and `pre-migration` run against the local database with real data and a local `rclone crypt` remote; the files in the remote are encrypted; the passwords saved outside the configuration are used on a clean `rclone` configuration to read them; `restore.sh` restores one file into a separate database and the row counts of users, classes, tasks and submissions are equal; the retention removes only old files. The date and the result are written in `docs/deployment.md`. The copy outside the server is checked on the server after the backup target is chosen.
- **Server checklist (FR-014):** the steps are completed on the server and the date is written in `docs/deployment.md`.
- The security checks of FR-019 are listed with their expected results; they are carried out in the final production test.

Frontend tests do not change (no frontend code change).

## Technical Notes

- **HSTS:** the API already sends `Strict-Transport-Security` for HTTPS requests (feature 026); Caddy sends it only for web pages (the last `handle` block), so `/api` responses have one header. The value for web pages is `max-age=31536000` without `includeSubDomains` and `preload` (a preload cannot be undone easily).
- **Content Security Policy for web pages:** `default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data: blob: https://tile.openstreetmap.org https://${PHOTO_HOST}; connect-src 'self'; font-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'`.
- **Scripts with `sudo` and backup permissions (T021, T022):** Docker needs `sudo` on the server (the `deploy` user is not in the `docker` group), so the scripts run with `sudo` and the cron jobs in the crontab of root; `RCLONE_CONFIG` gives the `rclone` configuration of the `deploy` user. `backup.sh` sets `umask 077`, so the backup files are readable only by their owner.
- **CSP browser check (T019):** checked in Chrome on the local stack (home, registration, login, profile, class list, class information, task creation with the map and OpenStreetMap tiles, task list, task with help and a GBIF photo, confirmation dialog). No policy violation was found, so the policy was not relaxed (no `'unsafe-inline'`, no `'unsafe-eval'`).
- **Client address:** Caddy replaces any `X-Forwarded-*` header sent by the internet and adds the real client address; the API trusts only `${CADDY_IP}`. The forged header check is in FR-019. `${EDGE_SUBNET}` contains only `web` and `api` (a `/29` has six usable addresses), so no unneeded container shares the network with Caddy. Docker gives the `api` address automatically and could give it the address of Caddy (found in the local deployment test), so the network has `ip_range: ${EDGE_IP_RANGE}` (a `/30` that does not contain `${CADDY_IP}`).
- **Network isolation:** `backend` is `internal`, so `db` and `migrate` cannot reach the internet and nothing from outside can reach them; `api` is also on `edge`, which has outbound access, so it can reach GBIF. `web` (Caddy) needs outbound access for the certificates.
- **Ports and the firewall:** a port published by Docker bypasses `ufw`, so the safety of the ports comes from publishing only the ports of `web` in Compose; `ufw` additionally closes everything except SSH, 80 and 443.
- **Same version of the code:** the bundle and the published API come from one `build` stage, so they cannot differ; `update.sh` also compares the labels and refuses a dirty working tree. A version is the short commit id; the previous images stay on the server for the rollback.
- **Startup order (FR-013):** Compose guarantees only `db` → `api` (`depends_on` with the health check of `db`); `api` does not wait for `migrate`. The order PostgreSQL ready → migrations finished → API started is kept by the procedures: the first deployment (`up -d db`, `run --rm migrate`, `up -d api web`) and `update.sh`. `up -d` without service names would start `migrate` and `api` together, so the documentation always names the services. The Compose file is not changed for this.
- **Version and the production name (after the Copilot review):** `update.sh` writes the deployed `APP_VERSION` into `deploy/.env` as soon as the migrations succeeded, so the file always matches the migrated database and later `dc` commands use the deployed images (a failure before the migration leaves the previous version in the file); `backup.sh` stops when `BACKUP_REMOTE` is not an `rclone crypt` remote; `restore.sh` checks the file with `pg_restore --list` before anything is deleted; the rollback sets the previous version there. `restore.sh` applies the safeguards (`--replace`, a person at the terminal, the typed name, a stopped API) to the production name also when that database does not exist. `check-deployment.sh` requires 404 for the readiness variants and the exact mode 700 for `/keys`.
- **Update order:** stop `api` → `backup.sh pre-migration` → migration → start `api` → check. When the migration fails, `api` is not started automatically; the documentation tells the owner to check `__EFMigrationsHistory` and either start the previous version (`APP_VERSION=<previous> docker compose up -d api web`) or restore the pre-migration backup with `restore.sh --replace`. Downtime during the update is accepted. The first deployment is a separate procedure (`up -d db`, `run --rm migrate`, `up -d api web`) and does not stop anything.
- **Volume permissions:** `/keys` is created in the image and owned by `app` (user id 1654), so a new named volume gets the right owner. A volume that already exists keeps its owner; the documentation gives the `chown` command for it.
- **Backups and keys:** `rclone crypt` encrypts the file contents and the file names. The two crypt passwords (`password` and `password2`) are created once, kept in the owner's password manager and never in Git or in the backup storage. The `rclone.conf` on the server has the permissions `600`. `rclone obscure` is not encryption, so the file is treated as a secret. The restore test must use a clean configuration made from the saved passwords, not the file from the server.
- **Retention:** daily 8 days, weekly 29 days and pre-migration 29 days in the script (not in the settings); the promised 7 days and 4 weeks are always kept because cron runs at the same time every day. The kind `pre-migration` has the same retention as the weekly one (a choice recorded here, because the specification names no period for it).
- **Secrets:** `deploy/.env` is ignored by Git (`.env` is in `.gitignore`) and must have the permissions `600`; `POSTGRES_PASSWORD` uses letters and digits only, because it is placed into the connection string.
- **Not used:** Kubernetes, a second reverse proxy, Redis, a frontend container, CI/CD, zero-downtime deployment, monitoring systems.

## Constitution Check

- **1. Code quality:** complies. No C# class is added; the scripts are short and each has one purpose; one source for each value (`DOMAIN`, `PHOTO_HOST`, `CADDY_IP` are written once in `deploy/.env`).
- **2. Architecture:** complies. The request flow Controller → Service → `ApplicationDbContext` does not change; no Repository; no DTO or mapping change.
- **3. Testing:** complies. FR-001–FR-021 are covered by the tests and checks in the testing plan; the CORS behaviour has automated tests for Production and Development; infrastructure requirements are checked by the validation commands, the deployment check script and the recorded restore test.
- **4. Security:** complies. Secrets are not stored in Git (templates only); HTTPS is used in production; CORS is empty by default; the API and PostgreSQL ports are not published and PostgreSQL has no internet access; the containers do not run as root; the backups are encrypted; the Production start rules of feature 026 stay active.
- **5. Version control:** complies. The work is done in branch `027-deployment`, created from an updated `main`, and enters through a Pull Request.
- **6. Documentation:** complies. The specification is written before the code; README and `docs/` are updated in the same feature; no environment value is written in the code.
- **7. AI assistance:** complies. The files are reviewed and tested by the student; the Pull Request gets a separate AI review.
- **8. Simplicity:** complies. Docker Compose with four containers, two small networks, one named volume for each kind of data, shell scripts and cron; no Kubernetes, extra proxy, Redis or other component; the new tools (`dotnet-ef` in the build stage, `curl` in the API image, `rclone` on the server) have a recorded need; `update.sh` exists because the order of the update must be enforced.

**No exceptions. The plan complies with the constitution.**
