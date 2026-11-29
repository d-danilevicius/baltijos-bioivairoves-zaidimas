#!/usr/bin/env bash
# Backup of the PostgreSQL database (specs/027-deployment, user story 4).
# Usage: deploy/backup.sh <daily|weekly|pre-migration>
# Settings (BACKUP_DIR, BACKUP_REMOTE, POSTGRES_*) are read from deploy/.env.
# BACKUP_REMOTE must be an rclone crypt remote, so the files outside the server are encrypted.
# The old backups are removed only after the new one was created and copied successfully.
set -euo pipefail
umask 077  # the dumps hold personal data: only the owner can read the files and folders

kind="${1:-}"
case "$kind" in
  daily) retention_days=8 ;;        # one more day than the promised 7 days
  weekly) retention_days=29 ;;      # one more day than the promised 4 weeks
  pre-migration) retention_days=29 ;;
  *) echo "Usage: $0 <daily|weekly|pre-migration>" >&2; exit 2 ;;
esac

root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"
set -a
# shellcheck disable=SC1091
. deploy/.env
set +a
: "${BACKUP_DIR:?Set BACKUP_DIR in deploy/.env}"
: "${BACKUP_REMOTE:?Set BACKUP_REMOTE in deploy/.env}"

compose="${COMPOSE:-docker compose --env-file deploy/.env -f deploy/docker-compose.yml}"
target_dir="$BACKUP_DIR/$kind"
file_name="project-$kind-$(date +%Y%m%d-%H%M%S).dump"
partial="$target_dir/$file_name.partial"

log() { echo "$(date '+%Y-%m-%d %H:%M:%S') backup $kind: $1" | tee -a "$BACKUP_DIR/backup.log"; }
fail() { log "FAILED - $1"; rm -f "$partial"; exit 1; }

mkdir -p "$target_dir"

# 0. The remote must be an rclone crypt remote (name:path); a plain remote would receive the dump unencrypted.
remote_name="${BACKUP_REMOTE%%:*}"
if [ "$remote_name" = "$BACKUP_REMOTE" ] || ! rclone listremotes --long | awk -v name="${remote_name}:" '$1 == name && $2 == "crypt" { found = 1 } END { exit !found }'; then
  fail "BACKUP_REMOTE is not an rclone crypt remote"
fi

# 1. Dump (custom format). A failed or empty dump is never kept.
# shellcheck disable=SC2086
$compose exec -T db pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" --format=custom > "$partial" \
  || fail "pg_dump failed"
[ -s "$partial" ] || fail "the dump is empty"
mv "$partial" "$target_dir/$file_name"

# 2. Copy outside the server and check that the file is there.
rclone copy "$target_dir/$file_name" "$BACKUP_REMOTE/$kind/" || fail "the copy to $BACKUP_REMOTE failed"
rclone lsf "$BACKUP_REMOTE/$kind/" | grep -qx "$file_name" || fail "the file was not found in $BACKUP_REMOTE"

# 3. Retention, only after the new backup was created and copied.
find "$target_dir" -name 'project-*.dump' -mmin "+$((retention_days * 1440))" -delete \
  || fail "the local retention failed"
rclone delete "$BACKUP_REMOTE/$kind/" --min-age "${retention_days}d" || fail "the remote retention failed"

log "OK - $file_name"
