<p align="center"><img src="web/static/brand/logo-horizontal-light.svg" alt="DevHangar" height="48" /></p>

# DevHangar

Self-hosted web app for creating, running and connecting to devcontainer workspaces on a home server. You run one container on a machine with Docker, open the web UI, and manage your development environments from there. Connect from any computer with VS Code over Remote-SSH, or use the built-in browser terminal.

The full design, decisions and milestones are in [docs/DESIGN.md](docs/DESIGN.md).

## Features

- **Workspaces:** clone a repo, build its devcontainer with the official devcontainer CLI, then start, stop, restart, rebuild, duplicate or delete it. Select several workspaces to start or stop them together.
- **Live status:** build and operation logs, CPU and memory stats, and git status (branch, ahead/behind, dirty) stream to the UI over SignalR.
- **Detached Configs:** keep a devcontainer definition outside the repo's working tree. Run a devcontainer for a repo that has none, or override the repo's own, without git ever seeing it. The configs are versioned in a local git repo (the Config Store) and edited in a built-in editor.
- **Browser terminal and logs:** a shell into the container and its logs, from the workspace page.
- **Git and credentials:** use the host's SSH agent, or stored tokens (encrypted, never sent back to the UI). Set a default git identity.
- **Environment variables:** global variables with per-workspace overrides. Mark a variable as a secret to mask it in the UI and encrypt it at rest. Values reach lifecycle commands and login shells (VS Code, SSH, the browser terminal), and "Apply now" updates a running container.
- **Self-update:** check for and install new versions from Settings, with a database backup first and automatic rollback.
- **Themes:** several themes plus Light, Dark and System modes.

## Quick start (deployment)

You need a host with Docker Engine and the Compose plugin, `sshd` (for VS Code Remote-SSH) and an SSH agent if you clone over SSH.

### Guided install

```bash
curl -fsSL https://raw.githubusercontent.com/amura11/devhangar/main/scripts/install.sh | bash
```

The script asks where things should go, offering a default for each, then writes the files and starts DevHangar. Run it with `--yes` to accept every default, or `--no-start` to write the files without starting. Answers can also be preset with environment variables, e.g. `DEVHANGAR_DATA_DIR=/mnt/big/devhangar`. If you cloned the repo, run `scripts/install.sh` instead. If the repository is private, clone it and run the script from the checkout.

DevHangar runs as its own user, a system user named `devhangar` that the script creates if it is missing. Set `DEVHANGAR_USER` to use another existing user, or `DEVHANGAR_UID` to choose the id of a new one. The script makes that user and its group own the data directory, and it offers to add you to that group so you can still read and edit the files (log out and back in afterwards). It is safe to run again: it reuses existing users and repairs the ownership and permissions of the data directory, so you can use it to fix a broken setup or to switch users. Set `DEVHANGAR_ADD_TO_GROUP=n` to skip the group question. It also creates a `home` directory inside the data directory for the user, so `docker login` credentials, buildx state and git config survive container restarts and updates. Set `DEVHANGAR_CREATE_HOME=n` to skip it, and DevHangar uses a temporary home instead.

A system user cannot use your personal SSH agent. Clone private repositories over HTTPS with an access token, or run DevHangar as the user that owns the agent (`DEVHANGAR_USER=<your user>`).

### Manual install

Keep the config (compose file and `.env`) and the data in separate places:

| What | Suggested location | Notes |
|---|---|---|
| Config | `/opt/devhangar/` | `docker-compose.yml` and `.env` side by side. Compose reads `.env` from the compose file's folder. |
| Data | `/srv/devhangar/` | Database, clones, configs and backups. **Back this up.** |

```bash
sudo useradd --system --no-create-home --shell /usr/sbin/nologin --user-group devhangar
sudo mkdir -p /opt/devhangar /srv/devhangar /srv/devhangar/home
sudo chown $USER /opt/devhangar
sudo chown -R devhangar:devhangar /srv/devhangar
sudo chmod -R g+rwX /srv/devhangar
sudo find /srv/devhangar -type d -exec chmod g+s {} +     # new files inherit the group
sudo usermod -aG devhangar $USER                          # optional: lets you edit the data
cd /opt/devhangar
curl -fsSLO https://raw.githubusercontent.com/amura11/devhangar/main/docker-compose.yml
curl -fsSL https://raw.githubusercontent.com/amura11/devhangar/main/.env.example -o .env
# edit .env, then:
docker compose up -d
```

You don't need to clone the repo. Set these in `.env`:

| Variable | Purpose |
|---|---|
| `DEVHANGAR_DATA_DIR` | The data directory. Must be an absolute path (no `~`) and writable by `DEVHANGAR_UID`. It is mounted at the same path inside the container (the [same-path rule](docs/DESIGN.md)). |
| `DEVHANGAR_HOME` | Home directory for the user, normally `$DEVHANGAR_DATA_DIR/home`, so it is visible in the container and backed up with the data. Leave it empty to use a temporary directory; docker logins and tool config are then lost when the container is recreated. |
| `DOCKER_GID` | Group id of the host's `docker` group: `getent group docker \| cut -d: -f3`. |
| `DEVHANGAR_UID` | Id of the user to run as (`id -u devhangar`). It must own the data directory. The image adds the missing `/etc/passwd` entry itself, so any id works. |
| `DEVHANGAR_BIND` | Address to listen on (default all interfaces). Set it to your LAN or Tailscale IP. |
| `SSH_AGENT_SOCKET` | Path of the host's SSH agent socket. It must exist before you start, or Docker creates a directory in its place. On a headless host, run `loginctl enable-linger $USER` and a systemd user ssh-agent. |
| `DEVHANGAR_IMAGE` | Image to run (default `ghcr.io/amura11/devhangar:latest`). |

If the GHCR packages are private, run `docker login ghcr.io` on the host first.

Then open `http://<host>:8080`, set the **SSH host alias** under Settings (the name your computer uses to reach this host over SSH), and create a workspace from any repo with a `.devcontainer/devcontainer.json`. To build the image from source instead of pulling it, clone the repo and use `docker compose up -d --build`.

### Security

There is no built-in login. Access to the Docker socket is root-equivalent on the host, so anyone who can reach the UI controls the machine. Bind it to a LAN or Tailscale address and never expose it to the internet. State-changing requests and the WebSocket hubs reject cross-origin requests. See [docs/DESIGN.md §12](docs/DESIGN.md).

## Images and versions

CI publishes two images to GHCR, for amd64 and arm64:

- `ghcr.io/amura11/devhangar`: the app
- `ghcr.io/amura11/devhangar-updater`: the helper that replaces the app container when it updates itself

The tag of the GitHub Release is the version. Pick a channel by tag:

| Tag | What it is |
|---|---|
| `latest` | The newest stable release. |
| `1.2.3`, `1.2`, `1` | A specific release, or the newest release in a line (pin `1.2` to stay on it). `1` isn't published for 0.x. |
| `1.2.3-rc.1` | A pre-release. Never becomes `latest`. |
| `edge` | The latest commit on `main`. |
| `nightly` | A nightly build of `main`. |
| `sha-<commit>` | A specific commit on `main`. |

### Releasing

Merge to `main` and wait for CI to pass, then publish a GitHub Release:

```bash
gh release create v0.2.0 --target main --generate-notes
gh release create v0.2.0-rc.1 --target main --generate-notes --prerelease
```

Or use **Releases → Draft a new release** on GitHub and create the `vX.Y.Z` tag there. Publishing the release creates the tag, and CI builds and publishes the images for it. The tag is the version, with a leading `v`. A tag with a suffix such as `-rc.1` is a pre-release: tick **Set as a pre-release** so GitHub labels it too, since the images never become `latest` either way.

## Updating

**Settings → Updates** shows the running version and checks the registry for a newer image of the tag you run. **Update now** replaces the container for you. It backs up the database first and rolls back automatically if the new version doesn't become healthy. Checking only notifies. Automatic installs are off unless you turn them on and choose a time window. Details in [docs/DESIGN.md §13.4](docs/DESIGN.md).

You can also update by hand with `docker compose pull && docker compose up -d`.

## Development

Open the repo in VS Code and choose **Reopen in Container**. The dev container runs its own Docker daemon, so containers created while developing never touch the host. Then start both servers:

```bash
task run:backend     # API on :8080
task run:frontend    # UI on :5173, proxies /api and /hubs to :8080
```

`DEVHANGAR_DATA_DIR` (set to `/devhangar-data` by the dev container) is required: the API refuses to start without an absolute path. Open the UI on :5173.

[Task](https://taskfile.dev) wraps the common commands. Run `task` to list them all. The main ones:

| Task | What it does |
|---|---|
| `task check` | Everything CI runs: restore, format check, build, tests, web type check, web build. |
| `task test` | Backend tests. |
| `task format` | Format the C# code. |
| `task migrate:add -- <Name>` | Add an EF Core migration. |
| `task build:images` | Build the app and updater images locally. |

Code must follow [docs/CODING_STANDARDS.md](docs/CODING_STANDARDS.md). The build treats warnings as errors.

## Layout

```
.devcontainer/              Dev environment for working on DevHangar itself (docker-in-docker)
.github/workflows/ci.yml    Checks, and publishes the images
docs/                       Design doc, coding standards, brand preview, spike notes
docker/                     Dockerfiles for the app and the updater
scripts/install.sh          Guided installer
src/DevHangar.Api/          ASP.NET Core host: REST API, SignalR, serves the built UI
src/DevHangar.Core/         Domain and services (git, devcontainer CLI, Docker, updates, environment)
src/DevHangar.Data/         EF Core DbContext, stores and migrations (SQLite)
src/DevHangar.Updater/      The updater helper that swaps the container during a self-update
tests/                      Unit and integration tests
web/                        SvelteKit + Tailwind + Skeleton frontend
docker-compose.yml          Example deployment
Taskfile.yml                Task runner commands
```
