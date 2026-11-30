#!/usr/bin/env bash
# Minimal deployment check (specs/027-deployment, user story 6).
# Usage (from the repository root): deploy/check-deployment.sh https://<domain>
# Local stack with a local certificate: CHECK_INSECURE=1 deploy/check-deployment.sh https://localhost
set -u

base_url="${1:?Usage: deploy/check-deployment.sh https://<domain>}"
base_url="${base_url%/}"
host="${base_url#*://}"
compose="${COMPOSE:-docker compose --env-file deploy/.env -f deploy/docker-compose.yml}"
curl_options=(--silent --show-error --max-time 10)
[ "${CHECK_INSECURE:-0}" = "1" ] && curl_options+=(--insecure)

failed=0
pass() { echo "PASS: $1"; }
skip() { echo "SKIP: $1"; }
fail() { echo "FAIL: $1"; failed=1; }
# check "<passed text>" "<failed text>" <command...> : passes when the command succeeds
check() { local passed="$1" failed_text="$2"; shift 2; if "$@"; then pass "$passed"; else fail "$failed_text"; fi; }
# equals is called indirectly by check
# shellcheck disable=SC2329
equals() { [ "$1" = "$2" ]; }

status_of() { curl "${curl_options[@]}" --path-as-is --output /dev/null --write-out '%{http_code}' "$@"; }
body_of() { curl "${curl_options[@]}" --path-as-is "$@"; }
headers_of() { curl "${curl_options[@]}" --path-as-is --dump-header - --output /dev/null "$@" | tr -d '\r'; }
header_count() { printf '%s\n' "$1" | grep -ic "^$2:"; }

# 1. HTTP is redirected to HTTPS
redirect="$(headers_of "http://$host/" | head -n 1)"
location="$(headers_of "http://$host/" | grep -i '^location:')"
if echo "$redirect" | grep -Eq ' 30[1278] ' && echo "$location" | grep -qi 'https://'; then
  pass "HTTP is redirected to HTTPS"
else
  fail "HTTP is not redirected to HTTPS ($redirect)"
fi

# 2. The live check answers
check "/api/health answers 200" "/api/health does not answer 200" equals "$(status_of "$base_url/api/health")" 200

# 3. The readiness check is not served publicly (also in other forms)
for path in /api/health/ready /api/health/ready/ /API/HEALTH/READY //api/health/ready /api/./health/ready '/api/health/ready%2F'; do
  code="$(status_of "$base_url$path")"
  if [ "$code" = "404" ]; then
    pass "readiness is not served at $path ($code)"
  else
    fail "readiness is served at $path ($code)"
  fi
done

# 4. An application address returns the page
if [ "$(status_of "$base_url/login")" = "200" ] && body_of "$base_url/login" | grep -q 'id="root"'; then
  pass "/login returns the application page"
else
  fail "/login does not return the application page"
fi

# 5. Addresses of the API never return the application page
for path in /api /api/ /api/unknown /API/unknown; do
  type="$(headers_of "$base_url$path" | grep -i '^content-type:')"
  if ! echo "$type" | grep -qi 'text/html' && ! body_of "$base_url$path" | grep -q 'id="root"'; then
    pass "$path does not return the application page"
  else
    fail "$path returns the application page"
  fi
done

# 6. Headers of a web page
page_headers="$(headers_of "$base_url/")"
for name in Strict-Transport-Security Content-Security-Policy X-Content-Type-Options Referrer-Policy; do
  check "web page has one $name" "web page does not have exactly one $name" equals "$(header_count "$page_headers" "$name")" 1
done
csp="$(printf '%s\n' "$page_headers" | grep -i '^content-security-policy:')"
check "CSP has frame-ancestors 'none'" "CSP has no frame-ancestors 'none'" grep -q "frame-ancestors 'none'" <<<"$csp"
if grep -q "unsafe-inline" <<<"$csp"; then fail "CSP contains 'unsafe-inline'"; else pass "CSP has no 'unsafe-inline'"; fi

# 7. Headers of the API (feature 026), each exactly once
api_headers="$(headers_of "$base_url/api/health")"
for name in X-Content-Type-Options Referrer-Policy Content-Security-Policy X-Frame-Options; do
  check "/api has one $name" "/api does not have exactly one $name" equals "$(header_count "$api_headers" "$name")" 1
done
check "/api has one Strict-Transport-Security" "/api does not have exactly one Strict-Transport-Security" equals "$(header_count "$api_headers" Strict-Transport-Security)" 1

# 7b. BETA: no indexing, the public about page and the notices file (user story 7)
for name in web:"$page_headers" api:"$api_headers"; do
  robots="$(printf '%s\n' "${name#*:}" | grep -i '^x-robots-tag:' | tr -d ' ' | tr '[:upper:]' '[:lower:]')"
  check "${name%%:*} has X-Robots-Tag noindex, nofollow once" "${name%%:*} does not have exactly one X-Robots-Tag: noindex, nofollow" equals "$robots" "x-robots-tag:noindex,nofollow"
done

if [ "$(status_of "$base_url/about")" = "200" ] && body_of "$base_url/about" | grep -q 'id="root"'; then
  pass "/about returns the application page"
else
  fail "/about does not return the application page"
fi

# A missing file would return the application page, so the type and the content are checked
notices_type="$(headers_of "$base_url/THIRD_PARTY_NOTICES.txt" | grep -i '^content-type:')"
if [ "$(status_of "$base_url/THIRD_PARTY_NOTICES.txt")" = "200" ] && grep -qi 'text/plain' <<<"$notices_type" && body_of "$base_url/THIRD_PARTY_NOTICES.txt" | grep -q 'Leaflet'; then
  pass "/THIRD_PARTY_NOTICES.txt is plain text and names Leaflet"
else
  fail "/THIRD_PARTY_NOTICES.txt is missing, is not plain text or does not name Leaflet"
fi

# 8. A foreign origin gets no CORS permission
cors="$(headers_of -H 'Origin: https://evil.example' "$base_url/api/health" | grep -ic '^access-control-allow-origin:')"
check "a foreign Origin gets no CORS header" "a foreign Origin gets a CORS header" equals "$cors" 0

# 9. Ports that listen on the server
if command -v ss >/dev/null 2>&1; then
  open_ports="$(ss -ltnH | awk '{print $4}' | grep -Ev '^(127\.|\[::1\]|::1)' | sed 's/.*://' | sort -u | grep -Ev '^(22|80|443)$')"
  check "only ports 22, 80 and 443 listen" "other ports listen: $(echo "$open_ports" | tr '\n' ' ')" test -z "$open_ports"
else
  skip "ss is not available, the listening ports are not checked"
fi

# 10. Containers: ports, health, network, keys, logs
# The migration step runs with "run --rm", so it leaves no container; its success is checked by the procedure itself.
for service in db api; do
  ids="$($compose ps -a -q "$service" 2>/dev/null)"
  if [ -n "$ids" ] && ! docker inspect --format '{{json .NetworkSettings.Ports}}' "$ids" | grep -q 'HostPort'; then
    pass "$service publishes no port"
  else
    fail "$service publishes a port or is missing"
  fi
done

for id in $($compose ps -a -q 2>/dev/null); do
  name="$(docker inspect --format '{{index .Config.Labels "com.docker.compose.service"}}' "$id")"
  state="$(docker inspect --format '{{.State.Status}} {{.State.ExitCode}} {{if .State.Health}}{{.State.Health.Status}}{{end}}' "$id")"
  if [ "$name" = "migrate" ]; then
    check "migrate finished successfully" "migrate state: $state" equals "$state" "exited 0 "
  elif [ "$name" = "web" ]; then
    check "web is running (it has no health check)" "web state: $state" equals "$state" "running 0 "
  else
    check "$name is running and healthy" "$name state: $state" grep -Eq '^running 0 healthy$' <<<"$state"
  fi
  logging="$(docker inspect --format '{{.HostConfig.LogConfig.Config}}' "$id")"
  if grep -q 'max-size' <<<"$logging" && grep -q 'max-file' <<<"$logging"; then pass "$name has log rotation"; else fail "$name has no log rotation"; fi
done

if $compose exec -T db bash -c 'timeout 3 bash -c "exec 3<>/dev/tcp/1.1.1.1/443"' >/dev/null 2>&1; then
  fail "db can reach the internet"
else
  pass "db cannot reach the internet"
fi
if $compose exec -T api curl -fsS -m 10 -o /dev/null 'https://api.gbif.org/v1/occurrence/search?limit=0' >/dev/null 2>&1; then
  pass "api can reach GBIF"
else
  fail "api cannot reach GBIF"
fi

# The single quotes are intended: the command is expanded inside the container.
# shellcheck disable=SC2016
keys="$($compose exec -T api sh -c 'echo "$(id -u) $(stat -c "%u %a" /keys)"; test -w /keys && echo writable' 2>/dev/null | tr '\n' ' ')"
read -r process_user keys_owner keys_mode writable <<<"$keys"
if [ -n "$process_user" ] && [ "$process_user" != "0" ] && [ "$keys_owner" = "$process_user" ] && [ "$writable" = "writable" ] && [ "$keys_mode" = "700" ]; then
  pass "/keys belongs to the non-root user $process_user, is writable and closed to others ($keys_mode)"
else
  fail "/keys check failed ($keys)"
fi

[ "$failed" = "0" ] && echo "All checks passed." || echo "Some checks failed."
exit "$failed"
