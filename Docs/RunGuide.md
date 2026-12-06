# Run everything on a Mac

The full stack: Keycloak, the six APIs and the client. Start them in the order below so the services can find each other.

## Once only
- .NET 10 SDK (`dotnet --version` should say 10.x)
- Node (`node --version`)
- Docker Desktop (`brew install --cask docker`, then open it once and wait until it says it is running)

## Start, in this order
Use one Terminal tab for each command, all from the `TheMissingPiece` folder. Leave them running.

**1. Keycloak.** The passwords are not in the repo, so create your own `.env` first (it is git-ignored):

```bash
cp .env.example .env
```

Open `.env` and fill in the three values: `KC_BOOTSTRAP_ADMIN_USERNAME`, `KC_BOOTSTRAP_ADMIN_PASSWORD` and `PLAYER_PASSWORD`. Do not use `|` or `&` in a password. `PLAYER_PASSWORD` is the password of the `player` user you sign in with. If Keycloak already ran once, run `docker compose down` first so the new password is imported.

```bash
docker compose up
```

It is ready when the log says `Realm 'missingpiece' imported` and `Listening on: http://0.0.0.0:8080`.

**2. The six APIs.** Start Case, Evidence, Identity and Investigation first, then Interview and Progress, since those call the others.

```bash
dotnet run --project src/CaseService.Api
```

```bash
dotnet run --project src/EvidenceService.Api
```

```bash
dotnet run --project src/IdentityService.Api
```

```bash
dotnet run --project src/InvestigationService.Api
```

```bash
dotnet run --project src/InterviewService.Api
```

```bash
dotnet run --project src/ProgressService.Api
```

| Service       | Port |
| ------------- | ---- |
| Identity      | 5001 |
| Case          | 5002 |
| Investigation | 5003 |
| Evidence      | 5004 |
| Interview     | 5005 |
| Progress      | 5006 |

**3. The client**

```bash
cd src/MissingPiece.Client && cp .env.example .env.local && npm install && npm run dev
```

## Use it
1. Open http://localhost:5173. It sends you to Keycloak.
2. Sign in as `player` with the `PLAYER_PASSWORD` you set in `.env`.
3. Pick a case and investigate. Open Profile to try the picture upload.

## Quick checks
- Keycloak: http://localhost:8080/realms/missingpiece shows JSON.
- Each API: `curl localhost:<port>/api/health` returns `{"status":"ok"}` (ports 5001 to 5006).
- The Interview service has no Botpress settings, so it uses scripted answers. That is expected.

## Stop
Press `Ctrl+C` in each API tab and in the client tab. Stop Keycloak with `Ctrl+C` in its tab, or:

```bash
docker compose down
```

## Start clean
Each service keeps its data in its own `.db` file, and the Identity service keeps pictures in a `profile-pictures/` folder. To wipe local data, stop everything and delete the `.db` files and that folder. They are recreated on the next start.

## Run the tests

```bash
dotnet test FinalProject.slnx
```

Just the Identity service:

```bash
dotnet test tests/IdentityService.UnitTests && dotnet test tests/IdentityService.IntegrationTests
```

Known at the time of writing: `InterviewService.IntegrationTests` does not compile and 2 `ProgressService.IntegrationTests` fail on master.

## Manual check of the profile picture (milestone 4)
1. Window 1: sign in, open Profile, save a name and email, choose a PNG or JPEG under 2 MB. The picture appears.
2. Window 2 (private window, standing in for another device): sign in as the same user, open Profile. The same picture appears without any upload.
3. Window 1: choose a different picture. Reload window 2: the new one appears.
4. Window 1: try a `.gif`, a file over 2 MB, and a text file renamed to `.png`. Each is refused and the picture stays the same.
5. Window 2: click Sign out and reload. It goes to the login and shows no picture. Window 1 still works.
6. DevTools, Network tab: the `picture` request has an `Authorization` header, the page image is a `blob:` URL with no token, and the response has `Cache-Control: private, no-store`.

## If something goes wrong
- **`docker compose up` says a variable "is missing a value":** `.env` does not exist or one of its three values is empty. See step 1.
- **Login says "user not found" or a wrong password:** sign in as `player` with `PLAYER_PASSWORD`. The Keycloak admin account is not in the app's realm. If you changed the password after Keycloak first ran, run `docker compose down` and start it again.
- **Redirect loop or sign-in error:** Keycloak is not running or not ready yet.
- **"Address already in use":** an old copy is still running on that port. Find it with `lsof -i :5001` (use the port in question) and stop it.
- **One page shows an error from a service:** that API's tab is stopped or crashed on start. Check its log.
