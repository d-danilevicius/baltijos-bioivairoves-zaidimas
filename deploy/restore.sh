#!/usr/bin/env bash
# Restore of a backup into a separate database (specs/027-deployment, user story 4).
# Usage: deploy/restore.sh <dump-file> <database-name> [--replace]
# A new database is created and the dump is restored into it. The script refuses to touch a database
# that is not empty or the production database (POSTGRES_DB) unless --replace is given, and then the
# owner must type the name of the database. The production database can be replaced only when the
# api container is stopped.
set -euo pipefail

dump="${1:-}"
name="${2:-}"
replace="${3:-}"
if [ -z "$dump" ] || [ -z "$name" ] || { [ -n "$replace" ] && [ "$replace" != "--replace" ]; }; then
  echo "Usage: $0 <dump-file> <database-name> [--replace]" >&2
  exit 2
fi
[ -s "$dump" ] || { echo "The dump file '$dump' does not exist or is empty." >&2; exit 1; }
[[ "$name" =~ ^[a-z][a-z0-9_]*$ ]] || { echo "The database name must be lowercase letters, digits and _." >&2; exit 1; }

root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"
set -a
# shellcheck disable=SC1091
. deploy/.env
set +a
compose="${COMPOSE:-docker compose --env-file deploy/.env -f deploy/docker-compose.yml}"

# The file must be a readable PostgreSQL archive; this is checked before anything is deleted.
# shellcheck disable=SC2086
$compose exec -T db pg_restore --list < "$dump" > /dev/null 2>&1 \
  || { echo "The file '$dump' is not a readable PostgreSQL backup. Nothing was changed." >&2; exit 1; }

# shellcheck disable=SC2086
psql_in() { $compose exec -T db psql -U "$POSTGRES_USER" -d "$1" -v ON_ERROR_STOP=1 -tA -c "$2" < /dev/null; }

exists="$(psql_in postgres "SELECT 1 FROM pg_database WHERE datname = '$name'")"
tables=0
[ -z "$exists" ] || tables="$(psql_in "$name" "SELECT count(*) FROM information_schema.tables WHERE table_schema NOT IN ('pg_catalog', 'information_schema')")"
# The production name needs the same safeguards also when that database does not exist (for example after it was dropped).
if [ "$tables" != "0" ] || [ "$name" = "$POSTGRES_DB" ]; then
  [ "$replace" = "--replace" ] || { echo "Database '$name' is not empty or is the production database. Use another name, or --replace." >&2; exit 1; }
  [ -t 0 ] || { echo "--replace needs a person to confirm it in the terminal." >&2; exit 1; }
  if [ "$name" = "$POSTGRES_DB" ]; then
    # shellcheck disable=SC2086
    [ -z "$($compose ps --status running -q api)" ] || { echo "Stop the api container first: docker compose stop api." >&2; exit 1; }
  fi
  read -r -p "This will DELETE database '$name'. Type its name to confirm: " answer
  [ "$answer" = "$name" ] || { echo "Not confirmed. Nothing was changed." >&2; exit 1; }
  if [ -n "$exists" ]; then
    psql_in postgres "DROP DATABASE \"$name\" WITH (FORCE)"
    exists=""
  fi
fi
[ -n "$exists" ] || psql_in postgres "CREATE DATABASE \"$name\""

# shellcheck disable=SC2086
$compose exec -T db pg_restore -U "$POSTGRES_USER" -d "$name" --no-owner --exit-on-error < "$dump"

echo "Restored '$dump' into database '$name'. Number of rows:"
for table in AspNetUsers Classes ClassTasks Submissions; do
  echo "  $table: $(psql_in "$name" "SELECT count(*) FROM \"$table\"")"
done
