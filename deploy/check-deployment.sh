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
[ "$(status_of "$base_url/api/health")" = "200" ] && pass "/api/health answers 200" || fail "/api/health does not answer 200"

# 3. The readiness check is not served publicly (also in other forms)
for path in /api/health/ready /api/health/ready/ /API/HEALTH/READY //api/health/ready /api/./health/ready '/api/health/ready%2F'; do
  code="$(status_of "$base_url$path")"
  if [ "$code" != "200" ] && ! body_of "$base_url$path" | grep -q '"status":"ready"'; then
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
  [ "$(header_count "$page_headers" "$name")" = "1" ] && pass "web page has one $name" || fail "web page does not have exactly one $name"
done
csp="$(printf '%s\n' "$page_headers" | grep -i '^content-security-policy:')"
echo "$csp" | grep -q "frame-ancestors 'none'" && pass "CSP has frame-ancestors 'none'" || fail "CSP has no frame-ancestors 'none'"
echo "$csp" | grep -q "unsafe-inline" && fail "CSP contains 'unsafe-inline'" || pass "CSP has no 'unsafe-inline'"

# 7. Headers of the API (feature 026), each exactly once
api_headers="$(headers_of "$base_url/api/health")"
for name in X-Content-Type-Options Referrer-Policy Content-Security-Policy X-Frame-Options; do
  [ "$(header_count "$api_headers" "$name")" = "1" ] && pass "/api has one $name" || fail "/api does not have exactly one $name"
done
[ "$(header_count "$api_headers" Strict-Transport-Security)" = "1" ] && pass "/api has one Strict-Transport-Security" || fail "/api does not have exactly one Strict-Transport-Security"

# 8. A foreign origin gets no CORS permission
cors="$(headers_of -H 'Origin: https://evil.example' "$base_url/api/health" | grep -ic '^access-control-allow-origin:')"
[ "$cors" = "0" ] && pass "a foreign Origin gets no CORS header" || fail "a foreign Origin gets a CORS header"

# 9. Ports that listen on the server
if command -v ss >/dev/null 2>&1; then
  open_ports="$(ss -ltnH | awk '{print $4}' | grep -Ev '^(127\.|\[::1\]|::1)' | sed 's/.*://' | sort -u | grep -Ev '^(22|80|443)$')"
  [ -z "$open_ports" ] && pass "only ports 22, 80 and 443 listen" || fail "other ports listen: $(echo "$open_ports" | tr '\n' ' ')"
else
  skip "ss is not available, the listening ports are not checked"
fi

# 10. Containers: ports, health, network, keys, logs
for service in db migrate api; do
  ids="$($compose ps -a -q "$service" 2>/dev/null)"
  if [ -n "$ids" ] && ! docker inspect --format '{{json .NetworkSettings.Ports}}' $ids | grep -q 'HostPort'; then
    pass "$service publishes no port"
  else
    fail "$service publishes a port or is missing"
  fi
done

for id in $($compose ps -a -q 2>/dev/null); do
  name="$(docker inspect --format '{{index .Config.Labels "com.docker.compose.service"}}' "$id")"
  state="$(docker inspect --format '{{.State.Status}} {{.State.ExitCode}} {{if .State.Health}}{{.State.Health.Status}}{{end}}' "$id")"
  if [ "$name" = "migrate" ]; then
    [ "$state" = "exited 0 " ] && pass "migrate finished successfully" || fail "migrate state: $state"
  else
    echo "$state" | grep -Eq '^running 0 (healthy)?$' && pass "$name is running and healthy" || fail "$name state: $state"
  fi
  logging="$(docker inspect --format '{{.HostConfig.LogConfig.Config}}' "$id")"
  echo "$logging" | grep -q 'max-size' && echo "$logging" | grep -q 'max-file' && pass "$name has log rotation" || fail "$name has no log rotation"
done

$compose exec -T db bash -c 'timeout 3 bash -c "exec 3<>/dev/tcp/1.1.1.1/443"' >/dev/null 2>&1 \
  && fail "db can reach the internet" || pass "db cannot reach the internet"
$compose exec -T api curl -fsS -m 10 -o /dev/null 'https://api.gbif.org/v1/occurrence/search?limit=0' >/dev/null 2>&1 \
  && pass "api can reach GBIF" || fail "api cannot reach GBIF"

keys="$($compose exec -T api sh -c 'echo "$(id -u) $(stat -c "%u %a" /keys)"; test -w /keys && echo writable' 2>/dev/null | tr '\n' ' ')"
read -r process_user keys_owner keys_mode writable <<<"$keys"
if [ -n "$process_user" ] && [ "$process_user" != "0" ] && [ "$keys_owner" = "$process_user" ] && [ "$writable" = "writable" ] && [ "${keys_mode: -1}" = "0" ]; then
  pass "/keys belongs to the non-root user $process_user, is writable and closed to others ($keys_mode)"
else
  fail "/keys check failed ($keys)"
fi

[ "$failed" = "0" ] && echo "All checks passed." || echo "Some checks failed."
exit "$failed"
