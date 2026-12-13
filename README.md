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
