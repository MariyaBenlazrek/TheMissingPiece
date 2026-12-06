FROM quay.io/keycloak/keycloak:26.4
# Azure Container Apps cannot bind-mount files, so the realm template and start script are baked into the image.
COPY missingpiece-realm.json /opt/keycloak/data/import-template/missingpiece-realm.json
COPY --chmod=755 start.sh /opt/keycloak/start.sh
ENTRYPOINT ["/bin/bash", "/opt/keycloak/start.sh"]
