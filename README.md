<p align="center"><img src="web/static/brand/logo-horizontal-light.svg" alt="DevHangar" height="48" /></p>

# DevHangar

Self-hosted web app for creating, running and connecting to devcontainer workspaces on a home server. You run one container on a machine with Docker, open the web UI, and manage your development environments from there. Connect from any computer with VS Code over Remote-SSH, or use the built-in browser terminal.

The full design, decisions and milestones are in [docs/DESIGN.md](docs/DESIGN.md).

## Features

- **Workspaces:** clone a repo, build its devcontainer with the official devcontainer CLI, then start, stop, restart, rebuild, duplicate or delete it. Select several workspaces to start or stop them together.
- **Live status:** build and operation logs, CPU and memory stats, and git status (branch, ahead/behind, dirty) stream to the UI over SignalR.
- **Detached Configs:** keep a devcontainer definition outside the repo's working tree. Run a devcontainer for a repo that has none, or override the repo's own, without git ever seeing it. The configs are versioned in a local git repo (the Config Store) and edited in a built-in editor.
- **Browser terminal and logs:** a shell into the container and its logs, from the workspace page.
- **Git and credentials:** use an SSH key DevHangar generates for you, stored tokens (both encrypted, never sent back to the UI), or the host's SSH agent. Set a default git identity.
- **Environment variables:** global variables with per-workspace overrides. Mark a variable as a secret to mask it in the UI and encrypt it at rest. Values reach lifecycle commands and login shells (VS Code, SSH, the browser terminal), and "Apply now" updates a running container.
- **Self-update:** check for and install new versions from Settings, with a database backup first and automatic rollback.
- **Themes:** several themes plus Light, Dark and System modes.

## Quick start (deployment)

You need a host with Docker Engine and the Compose plugin. DevHangar brings its own SSH server for VS Code, so the host needs no `sshd` setup.

### Guided install

```bash
curl -fsSL https://raw.githubusercontent.com/amura11/devhangar/main/scripts/install.sh | bash
```

The script asks where things should go, offering a default for each, then writes the files and starts DevHangar. Run it with `--yes` to accept every default, or `--no-start` to write the files without starting. Answers can also be preset with environment variables, e.g. `DEVHANGAR_DATA_DIR=/mnt/big/devhangar`. If you cloned the repo, run `scripts/install.sh` instead. If the repository is private, clone it and run the script from the checkout.

DevHangar runs as its own user, a system user named `devhangar` that the script creates if it is missing. Set `DEVHANGAR_USER` to use another existing user, or `DEVHANGAR_UID` to choose the id of a new one. The script makes that user and its group own the data directory, and it offers to add you to that group so you can still read and edit the files (log out and back in afterwards). It is safe to run again: it reuses existing users and repairs the ownership and permissions of the data directory, so you can use it to fix a broken setup or to switch users. Set `DEVHANGAR_ADD_TO_GROUP=n` to skip the group question. It also creates a `home` directory inside the data directory for the user, so `docker login` credentials, buildx state and git config survive container restarts and updates. Set `DEVHANGAR_CREATE_HOME=n` to skip it, and DevHangar uses a temporary home instead.

Private repositories need a credential. Under **Settings → Git credentials**, either generate an SSH key (DevHangar shows the public key to add to GitHub, GitLab and so on) or paste an HTTPS access token. Keys and tokens are encrypted at rest. Using the host's SSH agent instead is optional (see `SSH_AGENT_SOCKET` below), and a system user cannot use your personal agent.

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
| `DEVHANGAR_DATA_DIR` | The data directory. Must be an absolute path (no `~`). It is mounted at the same path inside the container (the [same-path rule](docs/DESIGN.md)). |
| `PUID` / `PGID` | The user and group id DevHangar runs as (default `1000`/`1000`; Unraid uses `99`/`100`). The container starts as root, gives the data directory to that user on first start, joins the group that owns the Docker socket, then drops to that user. No host user or `docker` group id is needed. |
| `DEVHANGAR_HOST_DATA_DIR` | Only if the data directory is mounted at a different path than it has on the host (some NAS templates do this). Set it to the host's path and `DEVHANGAR_DATA_DIR` to the mount path inside the container. The entrypoint links the host path to the mount and runs DevHangar with it, so Docker finds the files. Needs the default root start (`PUID`/`PGID`). |
| `DEVHANGAR_HOME` | Home directory for that user. Empty (the default) means `home` inside the data directory, so docker logins and tool config are kept and backed up with the data. |
| `DEVHANGAR_ADMIN_PASSWORD` | Optional login password. Empty means you create one in the browser with the setup token from the container log. See [Security](#security). |
| `DEVHANGAR_SSH_PORT` | Port of the built-in SSH server for VS Code (default `2222`; `0` turns it off). The compose file publishes the same port on the host. |
| `DEVHANGAR_SELF_UPDATE` | `true` lets DevHangar replace itself from Settings. The image defaults to `false`, so tools that manage the container (Unraid, Portainer, Watchtower) stay in charge; the compose file and `.env.example` turn it on. Checking for a new version works either way. |
| `DEVHANGAR_BIND` | Address to listen on (default all interfaces). Set it to your LAN or Tailscale IP. |
| `SSH_AGENT_SOCKET` | Optional. Path of the host's SSH agent socket, for git over SSH without a stored key. Also add `COMPOSE_FILE=docker-compose.yml:docker-compose.ssh-agent.yml` (download that file next to the compose file). The socket must exist before you start, or Docker creates a directory in its place. Most setups skip this and add an SSH key in the UI instead. |
| `DEVHANGAR_IMAGE` | Image to run (default `ghcr.io/amura11/devhangar:latest`). |

If the GHCR packages are private, run `docker login ghcr.io` on the host first.

The container log shows application events at Information and framework noise only from Warning up. To see more while debugging, set a log level per category with the standard ASP.NET Core variables, e.g. `Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command=Information` logs every SQL query, and `Logging__LogLevel__DevHangar=Debug` turns on DevHangar's own debug messages.

Then open `http://<host>:8080`, sign in (see [Security](#security)), and create a workspace from any repo with a `.devcontainer/devcontainer.json`.

### Connecting VS Code

DevHangar runs its own SSH server (port 2222, published by the compose file), separate from the host's. Under **Settings → Connect VS Code**:

1. Allow your computer: paste its public key, or press **Make a key for me** to download one.
2. Copy the `~/.ssh/config` entry shown there onto that computer.
3. Use **Open in VS Code** on a workspace. (You need the *Remote - SSH* and *Dev Containers* extensions.)

The server only accepts keys, only for the user DevHangar runs as, and its host key lives in the data directory, so it survives updates. Set `DEVHANGAR_SSH_PORT=0` to turn it off and use the host's own `sshd` instead: then set the **SSH host alias** under Settings to the host name in your `~/.ssh/config`. Anyone with an allowed key has the same power as someone signed in to the web UI. To build the image from source instead of pulling it, clone the repo and use `docker compose up -d --build`.

### Unraid, Portainer and plain `docker run`

The image is self-contained: it needs only the Docker socket, the data directory, `PUID`/`PGID` and the two ports. Draft templates (not yet tested on those platforms, not published) are in [deploy/](deploy/): an Unraid template, a Portainer stack and a Portainer app template file. Plain `docker run`:

```
docker run -d --name devhangar --restart unless-stopped \
  -p 8080:8080 -p 2222:2222 \
  -e PUID=1000 -e PGID=1000 -e DEVHANGAR_DATA_DIR=/srv/devhangar \
  -v /srv/devhangar:/srv/devhangar -v /var/run/docker.sock:/var/run/docker.sock \
  ghcr.io/amura11/devhangar:latest
```

### Security

Access to the Docker socket is root-equivalent on the host, so anyone who can reach the UI controls the machine. DevHangar therefore asks for a password:

- On the first start it prints a **one-time setup token** in the container log (`docker logs devhangar`). Open the UI, enter the token and choose a password.
- Or set `DEVHANGAR_ADMIN_PASSWORD` on the container, and there is no setup step. It takes precedence over a password chosen in the UI.
- Locked out? Start once with `DEVHANGAR_RESET_PASSWORD=1`: the stored password is cleared and a new setup token is printed. Remove the variable afterwards.
- `DEVHANGAR_AUTH=disabled` turns the login off, for use behind your own authentication. The self-checks then show a warning.

Sessions last 30 days, survive restarts and updates, and end when the password changes. Repeated wrong passwords are slowed down. If you update from a version without a login, you will see the setup screen after the update; the token is in the log. Even with a password, bind DevHangar to a LAN or Tailscale address and never expose it to the internet. State-changing requests and the WebSocket hubs reject cross-origin requests. See [docs/DESIGN.md §12](docs/DESIGN.md).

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
