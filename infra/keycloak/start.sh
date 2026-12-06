#!/bin/bash
# Fills the realm template from the container environment, then starts Keycloak with the import.
set -eu
mkdir -p /opt/keycloak/data/import
sed -e "s|PLAYER_PASSWORD_PLACEHOLDER|${PLAYER_PASSWORD}|g" \
    -e "s|PROGRESS_CLIENT_SECRET_PLACEHOLDER|${PROGRESS_CLIENT_SECRET}|g" \
    -e "s|CLIENT_URL_PLACEHOLDER|${CLIENT_URL:-http://localhost:5173}|g" \
    /opt/keycloak/data/import-template/missingpiece-realm.json > /opt/keycloak/data/import/missingpiece-realm.json
# start-dev (embedded H2) is enough for the course demo; behind Azure ingress KC_PROXY_HEADERS=xforwarded makes the issuer https.
exec /opt/keycloak/bin/kc.sh start-dev --import-realm
