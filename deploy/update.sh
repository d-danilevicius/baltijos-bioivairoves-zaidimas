#!/usr/bin/env bash
# Update of a running application (specs/027-deployment, user story 3).
# Usage (after "git pull" of the version to deploy): deploy/update.sh
# Order: clean working tree -> build -> same version check -> stop api -> backup -> migration -> start -> check.
# When the backup or the migration fails the script stops and the api stays stopped (see docs/deployment.md).
# The first deployment is a separate procedure and does not use this script.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"
set -a
# shellcheck disable=SC1091
. deploy/.env
set +a
compose="${COMPOSE:-docker compose --env-file deploy/.env -f deploy/docker-compose.yml}"

stop() { echo "STOP: $1" >&2; exit 1; }

# 1. Only a committed version is deployed.
[ -z "$(git status --porcelain)" ] || stop "the working tree has uncommitted changes."

# 2. The version is the short commit id; the previous images stay on the server for a rollback.
APP_VERSION="$(git rev-parse --short HEAD)"
export APP_VERSION
echo "Updating to version $APP_VERSION"

# 3. Build. A failed build changes nothing: the running containers are not touched.
# shellcheck disable=SC2086
$compose build api migrate web || stop "the build failed. The running application was not changed."

# 4. The API and the migration bundle must come from the same version.
api_version="$(docker image inspect --format '{{index .Config.Labels "app.version"}}' "baltijos-api:$APP_VERSION")"
migrate_version="$(docker image inspect --format '{{index .Config.Labels "app.version"}}' "baltijos-migrate:$APP_VERSION")"
[ "$api_version" = "$APP_VERSION" ] && [ "$migrate_version" = "$APP_VERSION" ] \
  || stop "the versions differ (api: $api_version, migrate: $migrate_version, expected: $APP_VERSION). The running application was not changed."

# 5. Stop the api, so nothing writes to the database during the backup and the migration.
# shellcheck disable=SC2086
$compose stop api

# 6. Backup before the migration. Without it the migration does not run.
"$root/deploy/backup.sh" pre-migration \
  || stop "the pre-migration backup failed, the migration did not run. The api is stopped."

# 7. Migration.
# shellcheck disable=SC2086
$compose run --rm migrate \
  || stop "the migration failed. The api is stopped. See the rollback in docs/deployment.md."

# Keep the deployed version in deploy/.env as soon as the schema is migrated: every later "docker compose" command
# reads it and must use the images that match the schema, also when the new API does not become healthy.
if grep -q '^APP_VERSION=' deploy/.env; then
  sed -i --follow-symlinks "s/^APP_VERSION=.*/APP_VERSION=$APP_VERSION/" deploy/.env
else
  echo "APP_VERSION=$APP_VERSION" >> deploy/.env
fi

# 8. Start and wait for the health check.
# shellcheck disable=SC2086
$compose up -d api web
for _ in $(seq 1 30); do
  # shellcheck disable=SC2086
  status="$(docker inspect --format '{{.State.Health.Status}}' "$($compose ps -q api)" 2>/dev/null || true)"
  [ "$status" = "healthy" ] && break
  sleep 5
done
[ "${status:-}" = "healthy" ] || stop "the api is not healthy after the update. Check: docker compose logs api."

# 9. Final check.
"$root/deploy/check-deployment.sh" "https://$DOMAIN"
