# Milestone 5: Azure deployment (Track 3)

`aspire deploy` (chosen over `azd up` because the AppHost already describes every resource, so no extra files are needed) publishes the AppHost into one Azure Container Apps environment, `aca-env`, with its own container registry and Log Analytics workspace. Run it from `src/MissingPiece.AppHost`. `aspire run` is unchanged and still starts everything locally.

## Environment type and region (findings)

- New environments in this subscription are created as **Container Apps Express**, so the AppHost calls `AsExpress()`. Express has no managed dashboard (`WithDashboard(false)`), no storage, no TCP ingress and no Key Vault references. That is why Postgres is a Flexible Server instead of a container, why the data volume is local-only, and why the APIs get their connection strings as plain Container App secrets (the Flexible Server resource would otherwise reference Key Vault).
- `westeurope` is blocked for the Azure for Students subscription (`RequestDisallowedByAzure`), and `canadaeast` refuses Flexible Servers ("Provisioning is restricted in this region"). The working deployment is in **`canadacentral`**, resource group `themissingpiece-cc`.
- Keycloak runs with 1 vCPU / 2Gi: the default size gets the JVM OOM-killed. Express scales to zero, so the first request after idle can take a minute while Keycloak starts.
- The generated `postgres-kv` Key Vault is created by Aspire but not read by any app.

## Ingress

| Resource | Ingress | Why |
| --- | --- | --- |
| client | external | The page the player opens. |
| keycloak | external | The browser signs in against it, and every API fetches its signing keys from the same public URL. |
| identity, case, investigation, evidence, interview, progress APIs | external | The browser calls each of them directly (`src/MissingPiece.Client/src/api.ts`). Every endpoint still requires a Keycloak JWT. |
| postgres | none (Azure Database for PostgreSQL Flexible Server) | Not a Container App; reached by the APIs with a connection string held as a Container App secret. |

All external endpoints are HTTPS only; Container Apps terminates TLS and the APIs run with forwarded headers.

## Secrets and parameters

Nothing secret is in the repo. The AppHost declares these parameters; the Aspire publisher turns each secret into a Container App secret (`secretRef`) and a `@secure()` Bicep parameter, never a plain environment value.

| Parameter | Secret | Used by |
| --- | --- | --- |
| `keycloak-admin-username` | no | Keycloak bootstrap admin |
| `keycloak-admin-password` | yes | Keycloak bootstrap admin |
| `player-password` | yes | `player` user in the realm import (12 characters or more) |
| `progress-client-secret` | yes | Keycloak `progress-service` client and the Progress API (`ServiceAuth__ClientSecret`) |
| `client-public-url` | no | Keycloak redirect URI, post-logout URI and web origin; the CORS origin of all six APIs |
| `postgres-admin-password` | yes | Flexible Server admin password (12+ characters, upper, lower, digits); used in the six connection-string secrets. The admin user is `mpadmin`. |

Do not use `|` or `&` in a secret: the Keycloak start script substitutes them with `sed`.

Set them once in the AppHost user secrets (or let `aspire deploy` prompt for the missing ones):

```bash
cd src/MissingPiece.AppHost
dotnet user-secrets set "Parameters:keycloak-admin-username" "<name>"
dotnet user-secrets set "Parameters:keycloak-admin-password" "<password>"
dotnet user-secrets set "Parameters:player-password" "<12+ characters>"
dotnet user-secrets set "Parameters:progress-client-secret" "<random>"
dotnet user-secrets set "Parameters:postgres-admin-password" "<12+ characters>"
```

## Two-pass deploy

Keycloak needs the client URL (redirect URI) and the client needs the Keycloak URL, so `client-public-url` is a parameter instead of a reference.

1. First deploy with `client-public-url` set to any `https://` placeholder. The output prints the environment default domain.
2. The client URL is `https://client.<default domain>`. Set it and deploy again:

```bash
dotnet user-secrets set "Parameters:client-public-url" "https://client.<default domain>"
aspire deploy
```

## Deployment evidence

Collect these after the second deploy and paste the output into this file (or screenshots next to it). Replace `<rg>` with the resource group `aspire deploy` created.

| Evidence | How |
| --- | --- |
| Deploy output | Save the full `aspire deploy` console output. |
| Registry images | `az acr repository list --name <registry> -o table`, then `az acr repository show-tags` for one image. The registry name is in the deploy output. |
| Resource list | `az resource list -g <rg> -o table` |
| URLs | `az containerapp list -g <rg> --query "[].{app:name,fqdn:properties.configuration.ingress.fqdn}" -o table` |
| Secrets are not plain env values | `az containerapp show -g <rg> -n keycloak --query "properties.template.containers[0].env"` shows `secretRef` for the passwords. |

## HTTPS smoke check

```bash
scripts/smoke-azure.sh <environment default domain>
```

It checks the client page and `config.js`, the Keycloak realm, `/health` on the six APIs, and that the Case API answers 401 without a token. It exits non-zero if any check fails. Then sign in once in a browser as `player` to prove the redirect URIs and CORS work end to end; the script cannot do that.

## Teardown

Preferred: `aspire destroy` (run from the AppHost folder). Otherwise everything the deploy created sits in one resource group, so deleting it removes the environment, registry, Log Analytics workspace and every app (including Keycloak's realm data and the Flexible Server database, which are not backed up):

```bash
az group delete --name <rg> --yes --no-wait
```

Check `az group exists --name <rg>` returns `false` after a few minutes. Also remove the AppHost user secrets if the passwords were real: `dotnet user-secrets clear --project src/MissingPiece.AppHost`.


## Evidence from the deployment (2026-12-06)

Resource group `themissingpiece-cc`, region `canadacentral`, environment default domain `politerock-03f3161b.canadacentral.azurecontainerapps.io`.

Public URLs: `https://<app>.politerock-03f3161b.canadacentral.azurecontainerapps.io` for `client`, `keycloak`, `identity-api`, `case-api`, `investigation-api`, `evidence-api`, `interview-api`, `progress-api`.

Registry `acaenvacr2c266pnf25hqc` repositories: case-api, client, evidence-api, identity-api, interview-api, investigation-api, keycloak, progress-api.

Resources in the group: container registry, Log Analytics workspace, Container Apps environment `acaenv2c266pnf25hqc` (Express), eight Container Apps, seven managed identities, Flexible Server `postgres-2c266pnf25hqc`, Key Vault `postgreskv-2c266pnf25hqc`.

Secrets: `az containerapp show -g themissingpiece-cc -n case-api` lists `ConnectionStrings__Cases` with `secretRef: connectionstrings--cases`, not a value.

Smoke check: `scripts/smoke-azure.sh politerock-03f3161b.canadacentral.azurecontainerapps.io` passed all 10 checks (client, config.js, Keycloak realm, six `/health`, Case API 401 without token).
