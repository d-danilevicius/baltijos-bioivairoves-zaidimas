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
- `edge`: `web` (fixed address `CADDY_IP`) and `api`. The API trusts only this address as the proxy (`ForwardedHeaders__KnownProxies__0`), so a forged `X-Forwarded-*` header from the internet is not used. `EDGE_SUBNET` is a `/29` network, so no other container can share it.

Volumes (they stay when the containers are recreated):

| Volume | Content |
|---|---|
| `db-data` | PostgreSQL data |
| `api-keys` | ASP.NET Core Data Protection keys (`/keys`, owner `app`, mode 700) |
| `caddy-data` | Caddy certificates |

After a server restart Docker starts the containers by itself (`restart: unless-stopped` for `db`, `api` and `web`). The order is: PostgreSQL healthy, then the migration step (run by the procedures below), then the API. The Docker logs of every container are rotated (`json-file`, 10 MB, 3 files).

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

All commands below are run from the repository root by the normal user (not root). To shorten them:

```bash
alias dc='docker compose --env-file deploy/.env -f deploy/docker-compose.yml'
```

## 3. Server preparation

Complete the checklist once on a clean server and write the date in the last column.

| # | Step | How to do and check it | Date |
|---|---|---|---|
| 1 | Create a normal user and add it to the `docker` group (after step 5) | `adduser deploy`, `usermod -aG docker deploy`. A member of `docker` can control the server, so keep this account protected. | |
| 2 | SSH keys only | Copy the public key (`ssh-copy-id deploy@<server>`) and check that the login works. In `/etc/ssh/sshd_config.d/10-hardening.conf` set `PasswordAuthentication no`, `PermitRootLogin no`, then `systemctl reload ssh`. Keep the first session open and test the login in a second one before closing it. | |
| 3 | Firewall allows only SSH, 80 and 443 | `ufw default deny incoming`, `ufw allow OpenSSH`, `ufw allow 80/tcp`, `ufw allow 443/tcp`, `ufw enable`, `ufw status`. Note: a port published by Docker bypasses `ufw`, so the Compose file publishes only 80 and 443 of `web`. | |
| 4 | Automatic security updates | `apt install unattended-upgrades`, `dpkg-reconfigure -plow unattended-upgrades`, check `systemctl status unattended-upgrades`. | |
| 5 | Docker Engine with the Compose plugin | Install from the official Docker apt repository (https://docs.docker.com/engine/install/ubuntu/); check `docker compose version` as the normal user; `systemctl is-enabled docker` must show `enabled`. | |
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
| `EDGE_SUBNET`, `CADDY_IP` | `/29` network of `web` and `api`, and a free address in it for Caddy |
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | database; use letters and digits only in the password (it is part of the connection string) |
| `PHOTO_HOST` | host of the GBIF photos; used by the API (`Gbif:PhotoHosts`) and by the Content Security Policy |
| `APP_VERSION` | version of the images; `update.sh` sets it from the Git commit |
| `BACKUP_DIR`, `BACKUP_REMOTE` | local backup folder and the `rclone crypt` remote (see "Backups") |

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
   deploy/check-deployment.sh https://<domain>
   ```

   Every item must be `PASS`. If Caddy cannot get the certificate, read `dc logs web` (usually the domain does not point to the server yet).
6. Set up the backups (section "Backups").

A key volume that was created by an earlier run as root keeps its owner. Give it to the API user:

```bash
docker run --rm -v baltijos_api-keys:/keys busybox sh -c 'chown 1654:1654 /keys && chmod 700 /keys'
```
