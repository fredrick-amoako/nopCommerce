#!/bin/bash
# =============================================================================
# nopCommerce Container Health Monitor
# Multi-layer monitoring: Docker health, system resources, email queue,
# webhook alerts. Run by cron every 5 minutes.
# Set MONITOR_DRY_RUN=1 to report what it would do without restarting anything.
# =============================================================================
set -euo pipefail

readonly SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
readonly PROJECT_DIR="$(dirname "${SCRIPT_DIR}")"
readonly COMPOSE_FILE="${PROJECT_DIR}/docker-compose.prod.yml"
readonly LOG_FILE="/var/log/nopcommerce-monitor.log"
readonly STATE_DIR="/var/lib/nopcommerce-monitor"
readonly STATE_FILE="${STATE_DIR}/last_alert_state"

# Load webhook URL from .env if available
if [[ -f "${PROJECT_DIR}/.env" ]]; then
    # We use grep/sed to read WEBHOOK_URL instead of sourcing .env 
    # to avoid potential shell parsing issues with passwords/special chars
    # "|| true": with no WEBHOOK_URL line, grep exits 1 and pipefail would end the script here
    WEBHOOK_URL=$(grep '^WEBHOOK_URL=' "${PROJECT_DIR}/.env" | cut -d '=' -f2- | tr -d '"' | tr -d "'" || true)
fi
readonly WEBHOOK_URL="${WEBHOOK_URL:-}"
readonly DRY_RUN="${MONITOR_DRY_RUN:-0}"

# Ensure log and state directories exist
sudo touch "$LOG_FILE"
sudo chown ubuntu:ubuntu "$LOG_FILE"
[[ -d "$STATE_DIR" ]] || { sudo mkdir -p "$STATE_DIR" && sudo chown ubuntu:ubuntu "$STATE_DIR"; }

# =============================================================================
# Logging Functions
# =============================================================================

log() {
    echo "[$(date '+%Y-%m-%d %H:%M:%S')] $*" | tee -a "$LOG_FILE"
}

log_error() {
    log "ERROR: $*" >&2
}

# =============================================================================
# Alert Management (Prevents Spam)
# =============================================================================

can_send_alert() {
    local alert_type="$1"
    local cooldown_minutes="${2:-30}"  # Default 30 min cooldown

    local last_alert_file="${STATE_FILE}_${alert_type}"

    if [[ -f "$last_alert_file" ]]; then
        local last_alert_time=$(cat "$last_alert_file")
        local current_time=$(date +%s)
        local time_diff=$(( (current_time - last_alert_time) / 60 ))

        if [[ $time_diff -lt $cooldown_minutes ]]; then
            return 1  # Cannot send (in cooldown)
        fi
    fi

    return 0  # Can send
}

record_alert() {
    local alert_type="$1"
    date +%s > "${STATE_FILE}_${alert_type}"
}

# =============================================================================
# Notification Functions
# =============================================================================

send_discord_notification() {
    local title="$1"
    local message="$2"
    local color="${3:-15158332}"  # Default red
    local priority="${4:-warning}"

    [[ -z "$WEBHOOK_URL" ]] && return 0

    local hostname=$(hostname)
    local timestamp=$(date -u +%Y-%m-%dT%H:%M:%SZ)

    local payload=$(cat <<EOF
{
    "embeds": [{
        "title": "$title",
        "description": "$message",
        "color": $color,
        "timestamp": "$timestamp",
        "footer": {"text": "Server: $hostname | Priority: $priority"}
    }]
}
EOF
)

    if curl -sf -X POST -H "Content-Type: application/json" \
        -d "$payload" "$WEBHOOK_URL" > /dev/null 2>&1; then
        log "Notification sent successfully: $title"
        return 0
    else
        log_error "Failed to send notification"
        return 1
    fi
}

send_alert() {
    local alert_type="$1"
    local message="$2"
    local priority="${3:-warning}"

    log "ALERT [$priority/$alert_type]: $message"

    # Check cooldown
    if ! can_send_alert "$alert_type" 30; then
        log "Alert $alert_type in cooldown period, skipping notification"
        return 0
    fi

    # Determine color based on priority
    local color="16776960"  # Yellow
    [[ "$priority" == "critical" ]] && color="15158332"  # Red
    [[ "$priority" == "info" ]] && color="3447003"       # Blue

    # Send notification
    if send_discord_notification "nopCommerce Health Alert" "$message" "$color" "$priority"; then      
        record_alert "$alert_type"
    fi
}

# =============================================================================
# Health Check Functions
# =============================================================================

check_docker_containers() {
    local issues=0

    # Check if docker-compose file exists
    if [[ ! -f "$COMPOSE_FILE" ]]; then
        log_error "Docker compose file not found: $COMPOSE_FILE"
        return 1
    fi

    # Check nopCommerce app container
    if ! docker compose -f "$COMPOSE_FILE" ps --format "{{.Status}}" | grep -q "Up"; then        
        send_alert "container_app" "nopCommerce container is NOT RUNNING!" "critical"
        issues=$((issues + 1))
    else
        # Check health status
        local app_health=$(docker inspect --format='{{.State.Health.Status}}' nopcommerce_app 2>/dev/null || echo "unknown")
        if [[ "$app_health" == "unhealthy" ]]; then
            send_alert "container_app_health" "nopCommerce health status: $app_health (site check failed)" "warning"
            issues=$((issues + 1))
        fi
    fi

    # Check database container
    if ! docker compose -f "$COMPOSE_FILE" ps --format "{{.Status}}" | grep -q "Up"; then
        send_alert "container_db" "Database container is NOT RUNNING!" "critical"
        issues=$((issues + 1))
    else
        local db_health=$(docker inspect --format='{{.State.Health.Status}}' nopcommerce_db 2>/dev/null || echo "unknown")
        if [[ "$db_health" == "unhealthy" ]]; then
            send_alert "container_db_health" "Database health status: $db_health (SQL logs check failed)" "critical"
            issues=$((issues + 1))
        fi
    fi

    return $issues
}

check_disk_space() {
    local usage=$(df / | tail -1 | awk '{print $5}' | tr -d '%')
    local priority="warning"

    if [[ "$usage" -gt 95 ]]; then
        priority="critical"
        send_alert "disk_space" "Disk usage is at ${usage}% - CRITICAL! Server may freeze soon." "$priority"
    elif [[ "$usage" -gt 85 ]]; then
        send_alert "disk_space" "Disk usage is at ${usage}% - consider cleaning docker logs/images." "$priority"
    fi
}

check_memory() {
    # Calculate memory usage percentage
    local mem_info=$(free | grep Mem)
    local mem_total=$(echo "$mem_info" | awk '{print $2}')
    local mem_used=$(echo "$mem_info" | awk '{print $3}')
    local mem_pct=$(( mem_used * 100 / mem_total ))

    if [[ "$mem_pct" -gt 95 ]]; then
        send_alert "memory" "Memory usage is at ${mem_pct}% - CRITICAL! OOM killer may trigger." "critical"
    elif [[ "$mem_pct" -gt 90 ]]; then
        send_alert "memory" "Memory usage is at ${mem_pct}% - High swapped/used RAM detected." "warning"
    fi
}

check_application_response() {
    # Quick internal check if the app is responding to HTTP
    if ! curl -sf http://localhost:5000/health > /dev/null 2>&1; then
        send_alert "app_response" "Internal health check (localhost:5000/health) failed!" "warning"
    fi
}

check_email_queue() {
    # nopCommerce sends queued emails from a 60-second scheduled task. If that task's timer stops,
    # emails (order confirmations, account verification) pile up unsent with no error logged.
    # An app restart rebuilds the scheduler, so restart when emails are stuck AND the task has stopped.
    local psql=(docker exec nopcommerce_db psql -U "${POSTGRES_USER:-nopcommerce}" -d nopcommerce -At -c)

    local stuck
    stuck=$("${psql[@]}" "select count(*) from \"QueuedEmail\"
        where \"SentOnUtc\" is null and \"SentTries\" < 3
          and \"CreatedOnUtc\" < now() at time zone 'utc' - interval '10 minutes'
          and (\"DontSendBeforeDateUtc\" is null or \"DontSendBeforeDateUtc\" < now() at time zone 'utc')" 2>/dev/null) || {
        log_error "Email queue check: could not query the database"
        return 0
    }

    local task_idle_min
    task_idle_min=$("${psql[@]}" "select coalesce(floor(extract(epoch from (now() at time zone 'utc' - \"LastStartUtc\")) / 60), 9999)
        from \"ScheduleTask\" where \"Type\" like 'Nop.Services.Messages.QueuedMessagesSendTask%' and \"Enabled\"" 2>/dev/null) || task_idle_min=""

    [[ "${stuck:-0}" -gt 0 && "${task_idle_min:-0}" -ge 10 ]] || return 0

    local message="${stuck} email(s) stuck in the queue; the 'Send emails' task last ran ${task_idle_min} min ago."

    # restart at most once an hour, so a different fault can't cause a restart loop
    if ! can_send_alert "email_queue_restart" 60; then
        send_alert "email_queue" "${message} Already restarted the app within the last hour; needs a look." "critical"
        return 0
    fi

    if [[ "$DRY_RUN" == "1" ]]; then
        log "DRY RUN: would restart nopcommerce_app. ${message}"
        return 0
    fi

    record_alert "email_queue_restart"
    if docker restart nopcommerce_app > /dev/null; then
        send_alert "email_queue" "${message} Restarted the app to restore email sending." "warning"
    else
        send_alert "email_queue" "${message} App restart FAILED." "critical"
    fi
}

# =============================================================================
# Main Execution
# =============================================================================

main() {
    log "=== Starting health check ==="

    local exit_code=0

    check_docker_containers || exit_code=1
    check_disk_space
    check_memory
    check_application_response
    check_email_queue

    if [[ $exit_code -eq 0 ]]; then
        log "=== Health check completed - all systems normal ==="
    else
        log "=== Health check completed - ISSUES DETECTED ==="
    fi

    return $exit_code
}

# Run main function
main "$@"
