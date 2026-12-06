#!/bin/bash
# HTTPS smoke check for the Azure deployment. Usage: scripts/smoke-azure.sh <environment default domain>
# Example: scripts/smoke-azure.sh nicehill-1a2b3c4d.westeurope.azurecontainerapps.io
set -u
domain="${1:?Pass the Container Apps environment default domain}"
fail=0

check() { # name url expected-status [grep-text]
  local body status
  body=$(curl -sS -m 30 -o /dev/stdout -w '\n%{http_code}' "$2") || { echo "FAIL $1: no response from $2"; fail=1; return; }
  status=${body##*$'\n'}
  if [ "$status" != "$3" ] || { [ -n "${4:-}" ] && ! grep -q "$4" <<<"$body"; }; then
    echo "FAIL $1: $2 returned $status (wanted $3)"; fail=1
  else
    echo "ok   $1: $2 -> $status"
  fi
}

check client "https://client.$domain/" 200 "The Missing Piece"
check client-config "https://client.$domain/config.js" 200 "OIDC\|VITE_OIDC_AUTHORITY"
check keycloak-realm "https://keycloak.$domain/realms/missingpiece" 200 '"realm":"missingpiece"'
for api in identity case investigation evidence interview progress; do
  check "$api-health" "https://$api-api.$domain/health" 200
done
# A protected endpoint must refuse a request without a token.
check case-requires-token "https://case-api.$domain/api/cases" 401

exit $fail
