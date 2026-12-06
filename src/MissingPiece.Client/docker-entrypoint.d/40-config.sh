#!/bin/sh
# nginx image runs this at start: writes the browser settings from the container environment.
cat > /usr/share/nginx/html/config.js <<EOT
window.__CONFIG__ = {
  VITE_OIDC_AUTHORITY: "${OIDC_AUTHORITY}",
  VITE_OIDC_CLIENT_ID: "${OIDC_CLIENT_ID:-missingpiece-client}",
  VITE_IDENTITY_API: "${IDENTITY_API}",
  VITE_CASE_API: "${CASE_API}",
  VITE_INVESTIGATION_API: "${INVESTIGATION_API}",
  VITE_EVIDENCE_API: "${EVIDENCE_API}",
  VITE_INTERVIEW_API: "${INTERVIEW_API}",
  VITE_PROGRESS_API: "${PROGRESS_API}"
}
EOT
