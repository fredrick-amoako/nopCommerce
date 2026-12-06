#!/bin/bash
# =============================================================================
# nopCommerce Backup Script
# Backs up the database (pg_dump) and the file volumes (pictures, plugins,
# App_Data), then copies both offsite to S3 when S3_BUCKET is set in .env.
# Run manually or via cron: 0 2 * * * /opt/nopcommerce/deploy/backup.sh
# Output is appended to backups/backup.log.
# =============================================================================
set -euo pipefail

# cron runs with a minimal PATH; the AWS CLI lives in /usr/local/bin or /snap/bin
export PATH="/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin:/snap/bin"

readonly SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
readonly PROJECT_DIR="$(dirname "${SCRIPT_DIR}")"
readonly BACKUP_DIR="${PROJECT_DIR}/backups"
readonly DATE=$(date +%Y%m%d_%H%M%S)
readonly RETENTION_DAYS=7

log() { echo "[$(date '+%Y-%m-%d %H:%M:%S')] $*"; }
die() { log "ERROR: $*" >&2; exit 1; }

# Load environment variables
[[ -f "${PROJECT_DIR}/.env" ]] || die ".env file not found at ${PROJECT_DIR}/.env"
set -a; source "${PROJECT_DIR}/.env"; set +a

S3_BUCKET="${S3_BUCKET:-}"

mkdir -p "${BACKUP_DIR}"
exec >> "${BACKUP_DIR}/backup.log" 2>&1
trap 'log "ERROR: backup failed at line ${LINENO}"' ERR

log "=== Starting Backup: ${DATE} ==="

# -----------------------------------------------------------------------------
# 1. Database backup (pg_dump custom format; restore with pg_restore)
# -----------------------------------------------------------------------------
log "Backing up database..."
readonly DUMP_FILE="${BACKUP_DIR}/nopCommerce_${DATE}.dump"

docker exec nopcommerce_db pg_dump -U "${POSTGRES_USER:-nopcommerce}" -d nopcommerce -F c -f "/tmp/nopCommerce_${DATE}.dump"
docker cp "nopcommerce_db:/tmp/nopCommerce_${DATE}.dump" "${DUMP_FILE}"
docker exec nopcommerce_db rm -f "/tmp/nopCommerce_${DATE}.dump"
[[ -s "${DUMP_FILE}" ]] || die "database dump is empty"
log "✓ Database dump created: $(du -sh "${DUMP_FILE}" | cut -f1)"

# -----------------------------------------------------------------------------
# 2. File volumes (pictures, plugins, App_Data). The live PostgreSQL data
#    directory is left out: copying it while the database runs isn't a
#    consistent backup, and the dump above already covers the database.
# -----------------------------------------------------------------------------
log "Creating compressed backup of file volumes..."
readonly VOLUMES_FILE="${BACKUP_DIR}/nopcommerce_volumes_${DATE}.tar.gz"

docker run --rm \
    -v nopcommerce_app_data:/data/app_data:ro \
    -v nopcommerce_plugins:/data/plugins:ro \
    -v nopcommerce_images:/data/images:ro \
    -v "${BACKUP_DIR}:/backup" \
    alpine tar -czf "/backup/nopcommerce_volumes_${DATE}.tar.gz" -C /data .

log "✓ Volume backup created: $(du -sh "${VOLUMES_FILE}" | cut -f1)"

# -----------------------------------------------------------------------------
# 3. Offsite copy to S3 (if configured). The bucket expires old copies itself.
# -----------------------------------------------------------------------------
if [[ -n "${S3_BUCKET}" ]]; then
    command -v aws >/dev/null 2>&1 || die "S3_BUCKET is set but the AWS CLI is not installed"
    log "Uploading to s3://${S3_BUCKET}/backups/ ..."
    aws s3 cp "${DUMP_FILE}" "s3://${S3_BUCKET}/backups/" --only-show-errors
    aws s3 cp "${VOLUMES_FILE}" "s3://${S3_BUCKET}/backups/" --only-show-errors
    log "✓ Uploaded to S3"
else
    log "ℹ S3_BUCKET not set. Backups stored locally only."
fi

# -----------------------------------------------------------------------------
# 4. Clean up old local backups
# -----------------------------------------------------------------------------
deleted=$(find "${BACKUP_DIR}" \( -name "*.tar.gz" -o -name "*.dump" \) -mtime +${RETENTION_DAYS} | wc -l)
find "${BACKUP_DIR}" -name "*.tar.gz" -mtime +${RETENTION_DAYS} -delete
find "${BACKUP_DIR}" -name "*.dump" -mtime +${RETENTION_DAYS} -delete

if [[ "${deleted}" -gt 0 ]]; then
    log "Cleaned up ${deleted} backup(s) older than ${RETENTION_DAYS} days"
fi

# -----------------------------------------------------------------------------
# Summary
# -----------------------------------------------------------------------------
total_size=$(du -sh "${BACKUP_DIR}" | cut -f1)
backup_count=$(find "${BACKUP_DIR}" \( -name "*.tar.gz" -o -name "*.dump" \) | wc -l)

log "=== Backup complete ==="
log "  Location: ${BACKUP_DIR}"
log "  Files:    ${backup_count} backup(s)"
log "  Size:     ${total_size} total"
