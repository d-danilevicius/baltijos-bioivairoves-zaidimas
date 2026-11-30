# Deployment

This document describes how the application runs on a server. It is written for one Ubuntu 24.04 LTS server (Hostinger KVM 2: 2 vCPU, 8 GB RAM, 100 GB NVMe, Lithuania) with Docker Compose. Specification: `specs/027-deployment/spec.md`.

The real domain, server address, passwords and keys are never stored in Git. The repository contains templates with placeholders only (`deploy/.env.example`).

## 1. Infrastructure

Four containers, started from `deploy/docker-compose.yml`:

| Container | Image | Purpose | Published ports |
|---|---|---|---|
| `web` | `caddy:2` | HTTPS and the redirect from HTTP, the files of the React build, proxy of `/api` to the API | 80, 443 |
| `api` | `mcr.microsoft.com/dotnet/aspnet:10.0-noble` | ASP.NET Core API, runs as the non-root user `app`, port 8080 inside the network | none |
| `db` | `postgres:17` | PostgreSQL | none |
| `migrate` | `mcr.microsoft.com/dotnet/runtime-deps:10.0-noble` | one-off step that applies the EF Core migrations (a migration bundle) and exits | none |

The frontend and the API use one domain, so CORS is not needed (`Cors:AllowedOrigins` is empty by default).

Networks:

- `backend` is `internal`: `db`, `migrate` and `api`. PostgreSQL has no access to the internet and cannot be reached from outside.
- `edge`: `web` (fixed address `CADDY_IP`) and `api`. The API trusts only this address as the proxy (`ForwardedHeaders__KnownProxies__0`), so a forged `X-Forwarded-*` header from the internet is not used. `EDGE_SUBNET` is a `/29` network, so no other container can share it. The addresses that Docker gives automatically come only from `EDGE_IP_RANGE` (a `/30` inside the subnet), so the API can never take the address of Caddy.

Volumes (they stay when the containers are recreated):

| Volume | Content |
|---|---|
| `db-data` | PostgreSQL data |
| `api-keys` | ASP.NET Core Data Protection keys (`/keys`, owner `app`, mode 700) |
| `caddy-data` | Caddy certificates |

After a server restart Docker starts the containers by itself (`restart: unless-stopped` for `db`, `api` and `web`). The order is: PostgreSQL healthy, then the migration step, then the API. Compose itself guarantees only `db` → `api`; the migration step is run before the API by the procedures below (first deployment and `update.sh`), so always name the services in `up -d`. The Docker logs of every container are rotated (`json-file`, 10 MB, 3 files).

## 2. Files

| File | Purpose |
|---|---|
| `.dockerignore` | files that are not sent to the image build |
| `deploy/api/Dockerfile` | API image and migration image from one build stage (same sources, same version) |
| `deploy/web/Dockerfile` | React build and the Caddy image |
| `deploy/web/Caddyfile` | routes, HTTPS and the headers of web pages |
| `deploy/docker-compose.yml` | the four containers, networks and volumes |
| `deploy/.env.example` | template of the settings; the real `deploy/.env` exists only on the server |
| `deploy/backup.sh` | database backup (see "Backups") |
| `deploy/restore.sh` | restore into a separate database (see "Backups") |
| `deploy/update.sh` | update of a running application (see "Update") |
| `deploy/check-deployment.sh` | check after a deployment (see "Deployment check") |

All commands below are run from the repository root by the normal user (not root). Docker commands use `sudo`. To shorten them:

```bash
alias dc='sudo docker compose --env-file deploy/.env -f deploy/docker-compose.yml'
```

Some commands below use the values of `deploy/.env` (for example `$POSTGRES_DB`, `${BACKUP_DIR}`). Load them into the shell first:

```bash
set -a; . deploy/.env; set +a
```

## 3. Server preparation

Complete the checklist once on a clean server and write the date in the last column.

| # | Step | How to do and check it | Date |
|---|---|---|---|
| 1 | Create a normal user with `sudo` rights; do not add it to the `docker` group | `adduser deploy`, `usermod -aG sudo deploy`. A member of `docker` has the rights of root, so Docker commands run with `sudo` instead. | |
| 2 | SSH keys only | Copy the public key (`ssh-copy-id deploy@<server>`) and check that the login works. In `/etc/ssh/sshd_config.d/10-hardening.conf` set `PasswordAuthentication no`, `PermitRootLogin no`, then `systemctl reload ssh`. Keep the first session open and test the login in a second one before closing it. | |
| 3 | Firewall allows only SSH, 80 and 443 | `ufw default deny incoming`, `ufw allow OpenSSH`, `ufw allow 80/tcp`, `ufw allow 443/tcp`, `ufw enable`, `ufw status`. Note: a port published by Docker bypasses `ufw`, so the Compose file publishes only 80 and 443 of `web`. | |
| 4 | Automatic security updates | `apt install unattended-upgrades`, `dpkg-reconfigure -plow unattended-upgrades`, check `systemctl status unattended-upgrades`. | |
| 5 | Docker Engine with the Compose plugin | Install from the official Docker apt repository (https://docs.docker.com/engine/install/ubuntu/); check `sudo docker compose version`; `systemctl is-enabled docker` must show `enabled`. | |
| 6 | Other tools | `apt install git rclone cron` (`rclone` and `cron` are used by the backups). | |
| 7 | DNS | The `A` record of the domain points to the server address before the first start (Caddy asks for the certificate on the first start). | |
| 8 | Files with secrets | `chmod 600 deploy/.env` and later `chmod 600 ~/.config/rclone/rclone.conf`. They are not inside a folder that Caddy serves (Caddy serves only `/srv` inside its container). Check with `ls -l`. | |

## 4. Settings

Copy the template and fill it:

```bash
cp deploy/.env.example deploy/.env
chmod 600 deploy/.env
nano deploy/.env
```

| Name | Meaning |
|---|---|
| `DOMAIN` | public domain, without `https://` |
| `EDGE_SUBNET`, `CADDY_IP`, `EDGE_IP_RANGE` | `/29` network of `web` and `api`, a free address in it for Caddy, and a `/30` range of the same network for the automatic addresses (it must not contain `CADDY_IP`; for `172.28.0.0/29` use `172.28.0.2` and `172.28.0.4/30`) |
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | database; use letters and digits only in the password (it is part of the connection string) |
| `PHOTO_HOST` | host of the GBIF photos; used by the API (`Gbif:PhotoHosts`) and by the Content Security Policy |
| `REGISTRATION_INVITE_CODE` | invitation code of the BETA registration (see section 13); empty means that the registration is closed |
| `REGISTRATION_OPEN` | `true` opens the registration without the code and the adult confirmation; `false` or empty keeps the rules of the invitation code (see section 13) |
| `APP_VERSION` | version of the images; `update.sh` sets it from the Git commit and writes it into `deploy/.env` as soon as the migrations succeeded |
| `BACKUP_DIR`, `BACKUP_REMOTE` | local backup folder and the `rclone crypt` remote (see "Backups") |

### Running the scripts (sudo)

The `deploy` user is not in the `docker` group (that would give it the rights of root), so Docker and the scripts run with `sudo`. `sudo` does not pass the `rclone` configuration of the normal user and Git refuses a repository of another owner, so define this function once (add it to `~/.bashrc`):

```bash
sx() { sudo env RCLONE_CONFIG="$HOME/.config/rclone/rclone.conf" GIT_CONFIG_COUNT=1 GIT_CONFIG_KEY_0=safe.directory GIT_CONFIG_VALUE_0="$HOME/baltijos" "$@"; }
```

Use `sx deploy/update.sh`, `sx deploy/backup.sh <kind>`, `sx deploy/restore.sh ...` and `sx deploy/check-deployment.sh ...`. The path of the `rclone` configuration is `~/.config/rclone/rclone.conf` of the `deploy` user. The `deploy/.env` file stays owned by `deploy` (mode 600).

## 5. First deployment

Use this procedure only on a server where the application has never run. It does not stop anything and makes no backup (there is no data yet). For a running application use "Update".

1. Get the code and set the version:

   ```bash
   git clone <repository-url> baltijos && cd baltijos
   git checkout main
   export APP_VERSION="$(git rev-parse --short HEAD)"
   ```

2. Create `deploy/.env` (see "Settings"). Write the same value into `APP_VERSION` there.
3. Build the images:

   ```bash
   dc build
   ```

4. Start the database, apply the migrations, start the API and Caddy:

   ```bash
   dc up -d db
   dc run --rm migrate
   dc up -d api web
   ```

   `migrate` waits until PostgreSQL is healthy and exits when the migrations are applied. If it fails, the API is not started; read the message and fix the cause (for example a wrong password in `deploy/.env`).
5. Check the deployment:

   ```bash
   sx deploy/check-deployment.sh https://<domain>
   ```

   Every item must be `PASS`. If Caddy cannot get the certificate, read `dc logs web` (usually the domain does not point to the server yet).
6. Set up the backups (section "Backups").

A key volume that was created by an earlier run as root keeps its owner. Give it to the API user:

```bash
sudo docker run --rm -v baltijos_api-keys:/keys busybox sh -c 'chown 1654:1654 /keys && chmod 700 /keys'
```

## 6. Update of a running application

Use this procedure when the application already runs. It is separate from the first deployment. Downtime during the update is accepted (the old API is stopped before the migrations).

```bash
git pull
sx deploy/update.sh
```

`update.sh` does these steps in this order and stops at the first failure:

1. Stops when the working tree has uncommitted changes (only a committed version is deployed).
2. Sets `APP_VERSION` to the short commit id. The previous images stay on the server for a rollback.
3. Builds `api`, `migrate` and `web`. When the build fails, the running containers are not changed.
4. Compares the labels `app.version` of the `api` and `migrate` images with the commit and stops when they differ (the migration step and the API must come from the same version of the code).
5. Stops the `api` container.
6. Makes a backup (`deploy/backup.sh pre-migration`). When the backup cannot be made, the migration does not run and the API stays stopped.
7. Runs the migrations (`dc run --rm migrate`). When they fail, the new API is not started and the API stays stopped.
8. Writes the new `APP_VERSION` into `deploy/.env` as soon as the migrations succeeded, so that the file always matches the migrated database and every later `dc` command (for example `dc up -d api web`) uses the deployed images and does not return to the previous version, also when the new API does not become healthy.
9. Starts `api` and `web` and waits until the API is healthy.
10. Runs `deploy/check-deployment.sh`.

When step 6 or 7 fails, the application is stopped on purpose. Read the message, then follow "Rollback".

## 7. Rollback

First find out what failed:

```bash
# the message of the migration step is the output printed by the failed command (`run --rm migrate` removes the container, so `dc logs migrate` shows nothing)
sudo docker images baltijos-api   # the previous versions that are still on the server
```

**A. The new version is faulty, the database was not changed** (the build or the migration failed before any change, or the version has no migration). Check the applied migrations:

```bash
dc exec db psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c 'SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY 1 DESC LIMIT 3;'
```

When the last migration is the one that the previous version knows, start the previous version:

```bash
sed -i "s/^APP_VERSION=.*/APP_VERSION=<previous-version>/" deploy/.env
dc up -d api web
sx deploy/check-deployment.sh https://<domain>
```

**B. A migration was applied that the previous version cannot use.** Restore the database from the backup made before the migrations (the newest file in `${BACKUP_DIR}/pre-migration/`, or the same file from the encrypted remote, see "Restore test"), then start the previous version:

```bash
dc stop api
sx deploy/restore.sh ${BACKUP_DIR}/pre-migration/<file>.dump "$POSTGRES_DB" --replace
sed -i "s/^APP_VERSION=.*/APP_VERSION=<previous-version>/" deploy/.env
dc up -d api web
sx deploy/check-deployment.sh https://<domain>
```

`restore.sh` first checks that the file is a readable PostgreSQL backup (`pg_restore --list`) and asks to type the database name, because the production database is deleted and created again. When the restore fails after the deletion, the database is incomplete: run `restore.sh` again with `--replace` and another backup file. Data that users saved after the backup are lost; the time of the backup is in the file name.

## 8. Backups

Three kinds of backups of the PostgreSQL database (`pg_dump`, custom format):

| Kind | When | Kept |
|---|---|---|
| `daily` | every day (cron) | 8 days (one more than the promised 7 days) |
| `weekly` | every Sunday (cron) | 29 days (one more than the promised 4 weeks) |
| `pre-migration` | in `update.sh` before the migrations | 29 days |

Every backup is written to `${BACKUP_DIR}/<kind>/` and copied to `${BACKUP_REMOTE}/<kind>/` outside the server. `BACKUP_REMOTE` is an `rclone crypt` remote, so the content and the names of the files are encrypted before they leave the server; `backup.sh` stops with an error when it is not a `crypt` remote. Old files (local and remote) are removed only after the new backup was created and copied. A failure stops the script with an error and is written with the date to `${BACKUP_DIR}/backup.log`. Backup files are never added to Git. The old files are removed only for the kind of the running backup: a weekly copy stays until the next weekly backup (up to about 5 weeks) and a pre-migration copy until the next pre-migration backup (it can stay for long when there is no update), so the terms in the table are not guaranteed for those two kinds; `/privacy` states no backup term.

### 8.1 Set up the encrypted remote

1. Create the remote of the storage outside the server (the storage is chosen by the owner) and a `crypt` remote on top of it:

   ```bash
   rclone config        # remote "offsite" for the storage
   rclone config        # remote "backup-crypt", type crypt, remote = offsite:<bucket-or-folder>,
                        # file names: standard, directory names: encrypt,
                        # password and password2 (salt): generate long random passwords
   chmod 600 ~/.config/rclone/rclone.conf
   ```

2. Save both passwords **outside the server and outside the backup storage** (the owner's password manager). Without them the backups cannot be read. `rclone obscure` is not encryption: the configuration file is a secret, never put it in Git. To read the saved passwords from the configuration use `rclone config show backup-crypt` and `rclone reveal <obscured-value>`.
3. Write the remote in `deploy/.env`: `BACKUP_REMOTE=backup-crypt:baltijos` and `BACKUP_DIR=/var/backups/baltijos` (the scripts run as root, so the folder belongs to root: `sudo mkdir -p /var/backups/baltijos && sudo chmod 700 /var/backups/baltijos`; new files get the mode `600` and new folders `700`, because the backups hold personal data).

### 8.2 Schedule

`sudo crontab -e` (the crontab of root, because Docker needs root; `RCLONE_CONFIG` gives the `rclone` configuration of the `deploy` user; repository path as on the server):

```cron
17 3 * * * RCLONE_CONFIG=/home/deploy/.config/rclone/rclone.conf /home/deploy/baltijos/deploy/backup.sh daily >> /var/backups/baltijos/cron.log 2>&1
47 3 * * 0 RCLONE_CONFIG=/home/deploy/.config/rclone/rclone.conf /home/deploy/baltijos/deploy/backup.sh weekly >> /var/backups/baltijos/cron.log 2>&1
```

Check the result: `sudo tail /var/backups/baltijos/backup.log`; a line with `FAILED` needs attention.

The tests of feature 027 used a folder on the same server as the `crypt` remote: it proves the encryption and the copy, but it is not a storage outside the server. In production the remote must be a storage outside the server. The cron jobs and the real storage are checked at the production deployment.

## 9. Restore test

Restore always goes into a separate database; the running database is not touched. Use a clean `rclone` configuration made from the saved passwords (not the file from the server) to prove that the backups can be read without the server. Type the passwords at the prompts of `rclone config`, never in the command line (they would stay in the shell history and be visible in the process list):

```bash
umask 077
export RCLONE_CONFIG="$(mktemp --suffix=.conf)"      # a new, empty configuration
rclone config                                        # create `offsite` and `backup-crypt` as in 8.1; type the saved passwords at the prompts
rclone lsf backup-crypt:baltijos/daily/              # the names are decrypted
mkdir -p /tmp/restore && rclone copy backup-crypt:baltijos/daily/<file>.dump /tmp/restore/
sx deploy/restore.sh /tmp/restore/<file>.dump restore_test
```

`restore.sh` prints the number of rows of `AspNetUsers`, `Classes`, `ClassTasks` and `Submissions`; compare them with the running database. Remove the test database and the files:

```bash
dc exec -T db psql -U "$POSTGRES_USER" -d postgres -c 'DROP DATABASE restore_test'
rm -rf /tmp/restore "$RCLONE_CONFIG"
unset RCLONE_CONFIG
```

Results of the tests:

| Date | Where | Backup file | Check | Result |
|---|---|---|---|---|
| 2026-11-29 | test server, local `crypt` remote (same server) | `project-daily-20261129-220232.dump` | the offsite file has no `PGDMP` and no table names; a clean `rclone` configuration reads it and the SHA-256 of the original and the decrypted file are equal; a wrong password reads nothing (exit code 3) | OK |
| 2026-11-29 | test server | the same file | `restore.sh` into `restore_test`: `AspNetUsers` 3, `Classes` 1, `ClassTasks` 9, `Submissions` 0, equal to the running database; a second restore into the same database is refused | OK |
| 2026-11-29 | test server | `pre-migration` | an old file (40 days) stays after a failed copy and is removed after a successful backup | OK |
| 2026-11-29 | test server | `daily`, `weekly`, `pre-migration` | new files have the mode 600 and new folders 700 | OK |
| 2026-11-30 | production server, `crypt` remote on Backblaze B2 (outside the server) | `project-daily-20261130-124339.dump` | the names and the content in the bucket are unreadable; wrong passwords cannot decrypt the names; a clean `rclone` configuration reads the file and the SHA-256 of the original and the decrypted file are equal | OK |
| 2026-11-30 | production server | the same file | `restore.sh` into `restore_test`: the schema matches the production database (14 tables, 10 migrations); this was an empty-database restore and did not verify users, classes, tasks or submissions; the test database and the files were removed | INCOMPLETE (repeat with real data) |

## 10. Deployment check

After every deployment (`update.sh` runs it at the end):

```bash
sx deploy/check-deployment.sh https://<domain>
```

For a local deployment with a local certificate: `sx env CHECK_INSECURE=1 deploy/check-deployment.sh https://<name>.localhost`, or (better) trust the local CA of Caddy: copy `/data/caddy/pki/authorities/local/root.crt` from the `web` container and run `sx env CURL_CA_BUNDLE=<path of root.crt> deploy/check-deployment.sh https://<name>.localhost` (without the certificate `curl` stops with `curl: (60)`). Use a name such as `test.localhost`, not `localhost`: ASP.NET Core does not send the HSTS header for the host `localhost`.

It prints `PASS`, `FAIL` or `SKIP` for each item and ends with a non-zero code when any item failed. It checks: HTTP is redirected to HTTPS; `/api/health` answers 200; `/api/health/ready` and its variants are not served; `/login` returns the page; `/api`, `/api/unknown` and the same in other letter case do not return the page; the headers of the web page and of `/api` (one of each); a foreign `Origin` gets no CORS header; only ports 22, 80 and 443 listen on the server; `db` and `api` publish no port; every container runs and is healthy (the migration step runs with `run --rm`, so it leaves no container, and the procedures stop when it fails); the log rotation is set; `db` cannot reach the internet and `api` can reach GBIF; `/keys` belongs to the non-root user of the API, is writable and closed to others. For the BETA it also checks: `X-Robots-Tag: noindex, nofollow` (once) on a web page and on `/api`; `/about` returns the page; `/THIRD_PARTY_NOTICES.txt` answers 200 as plain text and contains “Leaflet” (a missing file would return the application page).

The Content Security Policy is checked in a browser on the deployed site: open the home page, registration, login, profile, class list and class information, task creation with the location map, task list, a task with its help and a GBIF photo, and the confirmation dialog. The map tiles and the photo must load and the browser console must show no policy violation.

### Failure checks made on the test server (2026-11-29)

| Scenario | Result |
|---|---|
| wrong database password | the migration failed (`28P01`); `update.sh` stopped with exit code 1; `api` stayed stopped |
| different versions of the `api` and `migrate` images | `STOP: the versions differ`, exit code 1, the running application was not changed |
| the pre-migration backup fails (unknown remote) | `STOP`, exit code 1, the migration did not run, `api` stayed stopped; after a good run the application started again |
| `restore.sh` into the production database; `--replace` while `api` runs; a non-empty database | refused (exit code 1), nothing was changed |
| `docker compose restart` and a restart of the Docker service | all containers healthy; a login made before the restart stayed valid |
| new `api-keys` volume | owner 1654, mode 700, one key file |
| successful `update.sh` | the migration finished with exit code 0, `check-deployment.sh` passed; `migrate` has no `ports` in `docker compose config` |

With a local certificate the check inside `update.sh` fails (`curl: (60)`) unless `CURL_CA_BUNDLE` is set; a production certificate is trusted by `curl`.

## 11. Security checks left from feature 026

These checks need the real HTTPS server and the real proxy. They are carried out in the final production test, after the deployment.

| # | Check | How | Expected result | Date and result |
|---|---|---|---|---|
| 1 | Session cookie | log in with a test account and read `Set-Cookie` | `HttpOnly`, `Secure`, `SameSite=Lax`, no `Domain` | |
| 2 | Forged proxy headers | send requests with `X-Forwarded-For: 203.0.113.9` and `X-Forwarded-Proto: http` from the internet; send more requests than the limit | the headers are not trusted; the request limits count the real client address, not the address of Caddy (the limit is reached although the forged address changes) | |
| 3 | Lockout and limits | five wrong passwords for one account, then the correct password; many requests in a short time | the answer stays `401` and the account is locked for 15 minutes; too many requests return `429` with `Retry-After` | |
| 4 | Session time | stay inactive; stay logged in | the session ends after 15 minutes of inactivity and 2 hours after the login | |
| 5 | Restart of the API | `dc restart api` after a login | the session stays valid (the keys are on the volume) | |
| 6 | Headers | `curl -sI https://<domain>/` and `curl -sI https://<domain>/api/health` | web page: HSTS, CSP, `nosniff`, `Referrer-Policy`; `/api`: the four headers of feature 026 and HSTS, each once | |
| 7 | Readiness | `curl -si https://<domain>/api/health/ready` | not served (404) | |
| 8 | Other host name | `dc exec api curl -si -H 'Host: other.example' http://localhost:8080/api/health` | rejected (`400`) | |
| 9 | Key folder | `dc exec api stat -c '%u %a' /keys` | owner is the non-root user of the API (1654), mode `700` | |
| 10 | Closed ports | from another computer: `nmap -Pn -p 5432,8080,5000 <server-address>` | closed or filtered; only 22, 80 and 443 are open | |
| 11 | CORS | `curl -si -H 'Origin: https://evil.example' https://<domain>/api/health` | no `Access-Control-Allow-Origin` header | |

## 12. Troubleshooting

| Problem | What to check |
|---|---|
| No HTTPS certificate | `dc logs web`; the `A` record of the domain must point to the server and ports 80 and 443 must be open |
| A container is not healthy | `dc ps` and `dc logs <service>` |
| The API restarts in a loop and `dc logs api` shows `Access to the path '/app/appsettings.json' is denied` | the files of the repository have mode 600 (the `umask` of the `deploy` user is 0077) and were copied into the image with this mode; run `chmod -R go+rX backend/src/Project.Api` and repeat `sx deploy/update.sh` (Git does not see this change) |
| The API stops at the start with a message about the key folder | the `api-keys` volume was created as root; run the `chown` command at the end of "First deployment" |
| The API rejects every request | `DOMAIN` in `deploy/.env` must be the same as the address in the browser (`AllowedHosts`) |
| `migrate` fails | read the output printed by the failed `update.sh` or `dc run --rm migrate` (the container is removed after the run); check `POSTGRES_*` in `deploy/.env` and that `db` is healthy |
| The disk is full | `sudo docker system df`; remove old images (`sudo docker image prune`); the logs are rotated (3 files of 10 MB for each container) |
| The site is down after a server restart | `systemctl status docker`; `dc ps`; `dc up -d api web` |
| Users must log in again after the database was restored without the key volume | expected: the keys are in the separate volume, the sessions end, no data is lost |

## 13. BETA release

The application is published as a trial version for invited adult testers (feature 027, user story 7). It shows a BETA notice and a footer, has the public pages `/about` (the project) and `/privacy` (the privacy and cookie information), and the registration needs an invitation code.

### Invitation code

- Set `REGISTRATION_INVITE_CODE` in `deploy/.env` (a long random value; the real value exists only on the server and is never committed). Give it to the testers outside the application.
- The server compares it in constant time and never writes it to a log or a response. A registration also needs the adult confirmation.
- Empty value: the application starts, existing users can log in and the registration is closed (`inviteCode: Closed`).
- To change or remove the code, edit `deploy/.env` and run `dc up -d api`. Existing accounts are not affected.
- The registration form hides the invitation code field and the adult confirmation while the BETA registration is closed (`showBetaRegistrationFields` in `frontend/src/helpers/betaRegistration.ts`, now `false`). The server rules are the same: in Production a registration without the correct code and the adult confirmation is rejected. To let the testers register through the form, set the value to `true` and publish a new build.
- The adult confirmation does not fit the use in schools; review it before the public launch.

### Open registration for the BETA testers (feature 028)

- `REGISTRATION_OPEN` in `deploy/.env`: `false` or empty (default) keeps the rules above; `true` opens the registration without the invitation code and the adult confirmation, as in the development environment. It wins over `REGISTRATION_INVITE_CODE`, which can stay set for later.
- To open: set `REGISTRATION_OPEN=true` and run `dc up -d --force-recreate api` (the setting is read when the API starts). To close: set `false` (or empty) and recreate `api` again. Existing accounts stay and can log in.
- A value that is not `true` or `false` stops the start of the API (`dc logs api` shows the error); it never opens the registration.
- Check with otherwise valid registration data: a request without a code returns 201 when `REGISTRATION_OPEN=true`. With `REGISTRATION_OPEN=false` or empty it returns `400` with `inviteCode: Closed` if `REGISTRATION_INVITE_CODE` is empty, or `400` with `inviteCode: Invalid` if a code remains configured; in the latter case a registration with the correct code is still accepted. To reject all new registrations, also clear `REGISTRATION_INVITE_CODE` and recreate `api`.
- The registration form does not change: the invitation code field and the adult confirmation stay hidden.
- The request limit, the CSRF check, the lockout and the log of feature 026 apply as before.
- Open the registration only after the facts of the list “Before the public launch” that are not confirmed (the controller, the legal basis, the retention period, the hosting provider and its country, the recipients and the transfers outside the EEA) are known to the owner. They are not stated on `/privacy` until they are confirmed.

### No indexing

`deploy/web/Caddyfile` has `header X-Robots-Tag "noindex, nofollow"` at the site level, so every answer (pages, files and `/api`) has it. It only asks search engines not to index the site; it is not access control. No `robots.txt` is used. To remove it at the public launch, delete that line and run `dc up -d web`; the deployment check item for `X-Robots-Tag` must then be removed too.

### Notices file

`frontend/public/THIRD_PARTY_NOTICES.txt` is copied by the build to the root of the site and served by Caddy at `/THIRD_PARTY_NOTICES.txt` as plain text. It is linked from `/about`. Update it when a browser library is added or changed.

### Cookies and browser storage (source for the final privacy policy)

The page `/privacy` shows only two sentences: only the necessary cookies are used, and there are no advertising, analytics or tracking cookies. The facts below are checked in the code and are kept here for the final privacy policy.

| Item | Purpose | Duration |
|---|---|---|
| Login cookie (ASP.NET Core Identity) | keeps the user logged in | ends after 15 minutes without activity (`Session:InactivityMinutes`), at most 2 hours after the login (`Session:AbsoluteHours`) |
| Request forgery protection cookie (ASP.NET Core antiforgery) | protects the forms against forged requests | ends when the browser is closed |
| Browser session storage (`sessionStorage`, one marker) | tells the user that the session has ended | cleared when the tab is closed |

Not used: advertising, analytics and tracking cookies. External servers (OpenStreetMap map tiles and the photo host) receive the IP address of the visitor when the map and the photos are loaded.

### Test server check of the BETA release (2026-11-30)

| Check | Result |
|---|---|
| `update.sh` to version `72a7c84` (migration `AddObservationPhotoCredit`) | the migration finished; `check-deployment.sh`: all checks passed |
| `X-Robots-Tag: noindex, nofollow` on a web page and on `/api` | once on each |
| `/about` and `/THIRD_PARTY_NOTICES.txt` | the page and the plain text file with “Leaflet” |
| Registration without a code (`REGISTRATION_INVITE_CODE` empty), API request | 400, `inviteCode: Closed` |
| Registration with the correct code and the adult confirmation, API request | 201 |
| Login of the registered user and `GET /api/auth/me` | 200 and 200 |
| Code cleared, `api` recreated, registration without a code | 400, `inviteCode: Closed` |

The requests were made with `curl` (the form fields are hidden). The code was a random value kept only in `update.env`; it was cleared after the check. The test user stays on the test server.

### Production preparation (2026-11-30)

| Step | Result |
|---|---|
| Test server | stopped; the containers and the data volumes are kept |
| Production settings | a separate `production.env` outside Git (mode 600); `deploy/.env` links to it |
| Database | new database `biobaltija`; 10 migrations applied, 14 tables |
| HTTPS | certificate from Let's Encrypt; HTTP is redirected to HTTPS |
| `sx deploy/check-deployment.sh https://<domain>` | all checks passed |
| Registration | closed (`REGISTRATION_INVITE_CODE` empty): 400, `inviteCode: Closed`; 0 users |
| Backups | private Backblaze B2 bucket; `rclone crypt` remote `backup-crypt`; a real `daily` and a real `weekly` backup were created and copied |
| Encryption and restore | the files in the bucket are unreadable and a clean configuration reads them; the restore into `restore_test` checked only the schema of the empty database, so the restore of real data from the bucket is still to be tested |
| Cron | the crontab of root: `daily` at 03:17 and `weekly` on Sunday at 03:47 (server time, UTC); `weekly` was run with the environment of cron (`env -i`): exit code 0 |
| Test objects | the test database, the temporary files and the test file in the bucket were removed after confirmation |

`check-deployment.sh` needs `sudo` (it checks the containers with Docker); without it the Docker items fail. The passwords of the `crypt` remote and the application key of the bucket are kept outside the server.

### Deployment of feature 028 (2026-11-30)

| Step | Result |
|---|---|
| `git pull` and `sx deploy/update.sh` | version `4bb784f`; build and the backup before the migration succeeded; no migration was applied |
| First run | stopped: the API was not healthy (`Access to the path '/app/appsettings.json' is denied`); the cause was mode 600 of `appsettings.json` created by `git pull` with `umask 0077` (see section 12) |
| Fix and second run | `chmod -R go+rX backend/src/Project.Api`, then `sx deploy/update.sh`: all checks passed |
| `docker compose config` | `Registration__Open` is `false` when `REGISTRATION_OPEN` is not set and `true` when it is `true` |
| Registration before opening | `400`, `inviteCode: Closed`; `/privacy` shows the new text about the deletion of data |
| Opening | `REGISTRATION_OPEN=true` in `production.env` (copy before the change: `production.env.before-open`), `dc up -d --force-recreate api`; the API is healthy and the setting is `true` |
| Check | the owner registered and logged in on the production site |

### Before the public launch

- [ ] Complete the privacy information of `/privacy` before real users register: data controller, legal basis for each purpose, retention periods, recipients of the data and transfers outside the EEA (including the backup storage and the hosting), how a request to delete data is carried out, and the copyright holder. The owner opened the registration for the BETA testers on 2026-11-30 (`REGISTRATION_OPEN=true`) before these facts were confirmed; `/privacy` states only the confirmed facts. Close it again (section 13) if this is not acceptable.
- [ ] Legal check of the name “BioBaltija”.
- [ ] Confirm the copyright holder and the rules of the college about the project.
- [x] Set up the encrypted off-site backup storage with the cron jobs (section 8). Done 2026-11-30.
- [ ] Restore a backup that holds real users, classes, tasks and submissions from the off-site storage (section 9) before testers register.
- [ ] Run the final test on the real domain (section 11) and `deploy/check-deployment.sh` over HTTPS.
- [ ] Remove `X-Robots-Tag` (see “No indexing”).
