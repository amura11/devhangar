<p align="center"><img src="web/static/brand/logo-horizontal-light.svg" alt="DevHangar" height="48" /></p>

# DevHangar

Self-hosted web app for creating, running and connecting to devcontainer workspaces on a home server.

See [docs/DESIGN.md](docs/DESIGN.md) for the full design.

## Layout

```
.devcontainer/          Dev environment for working on DevHangar itself (docker-in-docker)
docs/                   Design doc and spike notes
src/DevHangar.Api/      ASP.NET Core host: REST API, SignalR, serves the built UI
src/DevHangar.Core/     Domain + services (git, devcontainer CLI, Docker)
src/DevHangar.Data/     EF Core DbContext + migrations (SQLite)
tests/                  Unit + integration tests
web/                    SvelteKit + Tailwind + Skeleton frontend
docker/Dockerfile       Production image
docker-compose.yml      Example deployment
```

## Development

Open the repo in VS Code and **Reopen in Container**. Then, in two terminals:

```bash
dotnet run --project src/DevHangar.Api      # API on :8080
npm run dev --prefix web                    # UI on :5173 (proxies /api and /hubs to :8080)
```

`DEVHANGAR_DATA_DIR` (set to `/devhangar-data` by the dev container) is required: the API refuses to start without an absolute path. Open the UI on :5173, set the **SSH host alias** under Settings, then create a workspace from any repo that has a `.devcontainer/devcontainer.json`.

The dev container runs its own Docker daemon, so containers created while developing never touch the host.

## Deployment (draft)

```bash
cp .env.example .env   # fill in DOCKER_GID, data dir, agent socket
docker compose up -d --build
```

## Updating

DevHangar can update itself. **Settings → Updates** shows the running version, checks the registry for a newer image of the tag you run, and replaces the container for you when you click **Update now**. It backs up the database first and rolls back automatically if the new version does not become healthy. Checking only notifies; automatic installs are off unless you turn them on and pick a time window. Details in [docs/DESIGN.md §13.4](docs/DESIGN.md).

Images are published by CI to `ghcr.io/<owner>/devhangar` and `ghcr.io/<owner>/devhangar-updater`. Set `DEVHANGAR_IMAGE` in `.env` to use a different image, or `DEVHANGAR_UPDATER_IMAGE` on the container if the updater lives under another name.
