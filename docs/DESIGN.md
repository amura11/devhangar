# DevHangar — Design Doc

> Self-hosted web app for creating, running and connecting to devcontainer workspaces on a home server (Mac Mini or any Docker host).

| | |
|---|---|
| **Status** | Draft v0.2 |
| **Date** | 2026-12-12 |
| **Name** | DevHangar |
| **Primary target host** | Intel Mac Mini (T2) running Arch Linux + Docker Engine — but host-agnostic by design |

---

## 1. Summary

DevHangar is one Docker container that you run on a machine with Docker. It serves a web UI where you:

1. Create a **Workspace**: a name, a git repo URL, a branch, and some options.
2. DevHangar clones the repo into a folder that belongs to that workspace.
3. DevHangar starts the repo's devcontainer, using the official `@devcontainers/cli`.
4. You open VS Code on any computer, connect to the host over Remote-SSH, and attach to the workspace's container. DevHangar gives you a one-click link or a copyable command for this.

DevHangar's main extra feature is **Detached Configs**: a devcontainer definition that DevHangar stores **outside the repo's working tree**. It lets you run a devcontainer for a repo that doesn't have one (or override a repo's own) without git ever seeing it. That removes the need for a custom main branch with a gitignore plus a separate devcontainer branch.

## 2. Goals & Non-Goals

### Goals
- Manage the whole lifecycle of devcontainer workspaces from a browser: create, clone, build, start, stop, rebuild, delete.
- Work with any repo that has a standard `.devcontainer/devcontainer.json` and needs no changes to support DevHangar.
- Run devcontainers for repos **without** one, with nothing written to the repo or its git index.
- Connect from VS Code on any machine on the network.
- Ship as one Docker image with one compose file to deploy.
- **Host-agnostic:** work against any Docker-API-compatible engine on any OS. Native Docker Engine on Linux is the primary target. Don't assume Docker Desktop, OrbStack, Colima, or macOS-only socket paths; anything host-specific is configuration.
- Personal use: one user on a trusted network.
- Container names a human can read in `docker ps` and VS Code's attach list.

### Non-Goals (for now)
- Multiple users, teams, or RBAC.
- Running containers on remote or multiple Docker hosts. DevHangar manages the Docker daemon it runs next to.
- Replacing Codespaces or Coder. There is no cloud provisioning, billing or quotas.
- Supporting editors other than VS Code. Anything that can attach to a container will probably work, but VS Code is the only one tested.
- Hosting a browser IDE (code-server). A later version could add this.

## 3. Glossary

| Term | Meaning |
|---|---|
| **Workspace** | The main unit in DevHangar: one repo clone (one branch), one devcontainer config, and one running (or stopped) container. |
| **Repo Config** | The devcontainer config committed in the repo (`.devcontainer/devcontainer.json` or `.devcontainer.json`). |
| **Detached Config** | A devcontainer config that DevHangar owns and stores outside the repo working tree, then passes to the CLI with `--config`. |
| **Config Store** | A local git repository under `DATA_DIR/configs` that holds every Detached Config and Template, so each one has a history. |
| **Template** | A reusable Detached Config, for example "Node 22 + pnpm" or ".NET 10 + SQLite". Workspaces can be created from it. Themed name if wanted: *Blueprint*. |
| **Operation** | A long-running action on a workspace (clone, up, rebuild, delete). Its log streams live to the UI. |
| **Host** | The machine running Docker and DevHangar, for example the Mac Mini. |

## 4. User Flows

### 4.1 Create a workspace (repo has a devcontainer)
1. **New Workspace** → enter the repo URL (SSH or HTTPS), with an optional branch and name.
2. DevHangar suggests a name from the repo (`owner-repo`) and checks that it is unique.
3. Options, all collapsed under "Advanced": git credential, dotfiles repo, environment variables, CPU and memory limits, and auto-start when the host boots.
4. **Create**: an Operation starts and the UI shows a live log:
   `Cloning → Detecting config → Building image → Starting container → Running postCreate → Ready`.
5. When it's ready, the workspace page shows **Open in VS Code**.

### 4.2 Create a workspace (repo has NO devcontainer)
1. Same as above. After cloning, DevHangar finds no Repo Config.
2. The UI asks for a config:
   - **Start from a Template** (yours, or one from the official containers.dev template index).
   - **Start from scratch**: an image picker plus a Features picker, or a raw JSON editor.
3. DevHangar saves this as a Detached Config for the workspace and runs `devcontainer up --config <detached path>`.
4. The repo working tree is never touched, so `git status` stays clean.

### 4.3 Override a repo's devcontainer
On the workspace settings page, set **Config source** to Detached and choose either:
- **Copy repo config as a starting point** (a fork), or
- **Start from a Template**.

You can switch back to the Repo Config at any time.

### 4.4 Day-to-day
- The dashboard lists every workspace with its status, branch, git dirty/ahead/behind indicator, uptime, and CPU/memory use.
- Each workspace has these actions: **Start**, **Stop**, **Restart**, **Rebuild**, **Rebuild (no cache)**, **Pull** (fast-forward only), **Open in VS Code**, **Logs**, **Delete**.
- **Delete** asks whether to keep the cloned folder, because there may be unpushed work. If the repo is dirty or has unpushed commits, DevHangar warns first.

### 4.5 Connect VS Code
The default method is **Remote-SSH to the host, then Dev Containers attach**:
1. Do this once per client machine: install the *Remote - SSH* and *Dev Containers* extensions and add the host to `~/.ssh/config`.
2. Click **Open in VS Code** in DevHangar. This opens a `vscode://` URI that connects over SSH to the host and attaches to the container in one step.
3. Fallbacks shown on the same panel:
   - A copyable `code --folder-uri "..."` command.
   - Manual steps: Remote-SSH → *Dev Containers: Attach to Running Container* → pick `devhangar-<name>`.

When VS Code attaches, it applies `customizations.vscode` (extensions and settings). The devcontainer CLI writes these into the image's `devcontainer.metadata` label, so Detached Configs get them too.

## 5. Architecture

```
┌──────────────────────────── Host (Mac Mini) ─────────────────────────────┐
│                                                                          │
│  ┌──────────────── devhangar container ────────────────┐                 │
│  │  ASP.NET Core (C#)                                  │                 │
│  │   ├─ REST API + SignalR hub                         │                 │
│  │   ├─ Static SvelteKit build (wwwroot)               │                 │
│  │   ├─ Operation queue (BackgroundService)            │                 │
│  │   ├─ GitService ───────► git CLI                    │                 │
│  │   ├─ DevcontainerService ► @devcontainers/cli (node)│                 │
│  │   ├─ DockerService ────► Docker.DotNet              │                 │
│  │   └─ EF Core ────────► SQLite (DATA_DIR/devhangar.db)│                 │
│  └───────┬──────────────────────────┬──────────────────┘                 │
│          │ /var/run/docker.sock     │ DATA_DIR (same path in & out)      │
│          ▼                          ▼                                    │
│   Docker daemon ───────► workspace containers ◄── bind mount of clones   │
│                                   ▲                                      │
└───────────────────────────────────┼──────────────────────────────────────┘
                                    │ SSH (Remote-SSH) + docker exec
                         VS Code on laptop / desktop
```

### 5.1 Key decisions

| Decision | Choice | Why |
|---|---|---|
| Devcontainer engine | Shell out to **`@devcontainers/cli`** | It is the reference implementation of the spec, covering Features, lifecycle hooks, compose-based configs and metadata labels. Reimplementing it in C# would be a project of its own. |
| Container state, logs, stats, events | **Docker.DotNet** | Typed API with streaming. Faster and cleaner than parsing `docker` CLI output. |
| Git | Shell out to the **git CLI** | LibGit2Sharp's SSH support is weak. The git CLI handles SSH agents, credential helpers and every edge case. |
| Long operations | In-process queue (`Channel<T>`) + `BackgroundService`, **at most one operation per workspace at a time** | Simple and enough for one user. Operations and their logs are saved to the DB so you can review them after a refresh or restart. |
| Live updates | **SignalR** | Built into ASP.NET and has a good TS client. Used for operation log lines, status changes and stats ticks. |
| Frontend hosting | SvelteKit with `adapter-static`, served by ASP.NET | One container and one port. In dev, Vite proxies `/api` and `/hubs`. |
| DB | SQLite via EF Core, with migrations | Fits the stack you like. No separate DB process to run. |
| Workspace ↔ branch | **One clone per workspace**, one branch checked out | Simple. Git worktrees (several branches sharing one clone) are a possible later addition. |
| Identity vs. display | **Labels for matching, readable names for people** | See §5.4. Code never matches on container names. |
| Config history | **Local git repo (Config Store)** | Free history, diffs and restore. Pushing to a private remote for backup can come later. |

### 5.2 ⚠️ The same-path rule (important)

DevHangar reaches the **host's** Docker daemon through the socket. When the devcontainer CLI asks Docker to bind-mount `/data/workspaces/foo`, the **daemon** resolves that path on the host, not inside the DevHangar container. So:

> **`DEVHANGAR_DATA_DIR` must be mounted into the DevHangar container at the exact same absolute path it has on the host.**

```yaml
volumes:
  - /srv/devhangar:/srv/devhangar   # same path on both sides
environment:
  DEVHANGAR_DATA_DIR: /srv/devhangar
```

At startup, DevHangar checks that this holds. It starts a throwaway container that bind-mounts a sentinel file and reads it back. If that fails, the UI shows a clear error. The SQLite DB can live anywhere; for simplicity it also goes under `DATA_DIR`.

On native Docker Engine on Linux (the primary target), nothing else is needed. If the engine runs inside a VM (Docker Desktop, Colima and similar), the host path must also be shared into that VM. The self-check catches this either way, so DevHangar needs no code specific to any runtime.

### 5.4 Container identity & naming

**Matching (code):** every resource DevHangar creates carries labels, and code finds containers, images and volumes only by label, never by name.

| Label | Value |
|---|---|
| `devhangar.workspace` | Workspace GUID (also passed as `--id-label`) |
| `devhangar.slug` | Workspace slug, for convenience when debugging |
| `devhangar.managed` | `true`, so `docker ps --filter label=devhangar.managed` lists everything DevHangar created |

**Display (humans):** the container gets the name `devhangar-<slug>`, for example `devhangar-amura-open-dance-pad`.
- How: after every successful `devcontainer up`, DevHangar calls `docker rename <id> devhangar-<slug>` through Docker.DotNet. This works the same for Repo and Detached Configs and doesn't need any changes to the user's `runArgs`. Renaming is safe because the devcontainer CLI finds its container by `--id-label`, not by name. A rebuild creates a new container, which DevHangar renames again.
- If another container already has that name, DevHangar adds a short suffix (`-2`) and logs a warning.
- If a Repo Config sets its own `--name` in `runArgs`, DevHangar keeps that name and doesn't rename the container.
- Also set the container **hostname** to the slug, using a Docker label or `--hostname` when the config allows, so terminal prompts show something useful. This is optional (nice-to-have).
- The M0 spike checks that renaming doesn't confuse the CLI or VS Code attach.

### 5.5 Idle auto-stop (default policy)

The policy is off by default. When turned on, globally or per workspace, a workspace counts as **idle** when **all** of these hold for `IdleStopMinutes` (default 60):
1. **No active exec sessions** in the container. VS Code's attach, `docker exec` shells and browser terminals all show up as running execs in `docker inspect` → `ExecIDs`.
2. **CPU below a threshold** (default 2%), averaged over the window, so builds or tests left running in a detached shell don't get killed.

When a workspace is idle, DevHangar stops it gracefully (`docker stop`) and records the reason. Later this can become configurable: schedules ("stop everything at 2am"), other signals, and per-workspace thresholds. The M0 spike checks that VS Code's attach session reliably shows up as a running exec.

### 5.3 On-disk layout

```
$DEVHANGAR_DATA_DIR/
├── devhangar.db
├── keys/                            # Data Protection keys (token encryption)
├── ssh/known_hosts
├── workspaces/
│   └── <slug>/
│       ├── <repo-folder>/           # the git clone (this is the --workspace-folder)
│       └── ops/                     # raw operation logs (also indexed in DB)
└── configs/                         # ← Config Store: its own git repo
    ├── .git/
    ├── workspaces/
    │   └── <slug>/                  # Detached Config (if used)
    │       ├── devcontainer.json
    │       └── Dockerfile           # optional, relative paths resolve from here
    └── templates/
        └── <template-slug>/devcontainer.json (+ assets)
```

`<repo-folder>` defaults to the repo's name (`git@github.com:owner/my-app.git` → `my-app`) and can be overridden when creating or duplicating a workspace. The devcontainer CLI mounts it at `/workspaces/<repo-folder>`, so tools that key on the path (such as Claude Code's per-project history) can tell workspaces apart. A name must be 1–100 letters, digits, `.`, `_` or `-` and start with a letter or digit. `ops`, `logs`, `tmp`, `cache`, `config` and `state` are reserved (case-insensitively) for DevHangar's own files; a repo with a reserved name gets `-repo` appended. Workspaces created before this change keep `repo`. Renaming the folder later is an operation: the clone is moved (failing first if the target exists), the container and any compose services are removed because their bind mount and compose project name come from the path, and the container is brought up again if it was running.

Detached Configs live in a completely separate tree from the clone, so the workspace's git can't see them. `git clean -fdx`, branch switches, pulls and resets never affect them.

## 6. Detached Configs (the key feature)

### 6.1 Mechanism
```
devcontainer up \
  --workspace-folder  $DATA/workspaces/<slug>/<repo-folder> \
  --config            $DATA/configs/workspaces/<slug>/devcontainer.json \
  --id-label          devhangar.workspace=<id> \
  --id-label          devhangar.managed=true \
  [--dotfiles-repository <url>] [--remove-existing-container] ...
```
- Relative paths inside the config (`build.dockerfile`, `build.context`, compose files) resolve from the config's own directory. So a Detached Config can ship its own Dockerfile.
- `--id-label` lets DevHangar find the container without depending on the CLI's default labels.
- The repo's working tree gets **zero** files. No `.gitignore` edits and no `.git/info/exclude` entries.

### 6.2 Optional "materialize" mode
Some workflows want the config **inside** the working tree, for example to use *Reopen in Container* or *Rebuild Container* from VS Code directly. For those, DevHangar can optionally:
- Write the config to `<repo-folder>/.devcontainer/`, and
- Add `.devcontainer/` to **`<repo-folder>/.git/info/exclude`**. This is a local-only ignore: it is never committed and is not shared.

The UI warns about the trade-offs: `git clean -fdx` will delete it, and it conflicts if the repo later adds its own `.devcontainer/`. The default stays pure detached mode.

### 6.3 Authoring
- **JSON editor:** CodeMirror 6 with JSONC support, using the official devcontainer.json schema for validation and autocomplete.
- **Guided builder (v2):** pick a base image and add Features from the containers.dev collection index (fetched and cached). It writes the same JSON.
- **Templates:** save any Detached Config as a Template, or create a workspace from one. Importing from the official templates index (`devcontainer templates apply`) is v2.
- **Validation:** run `devcontainer read-configuration` before saving so errors appear early.

### 6.4 Upstream drift
If a repo later adds its own devcontainer while the workspace uses a Detached Config, the dashboard shows a badge: "Repo now has its own devcontainer config — switch?"

### 6.5 Versioning (Config Store)
`DATA_DIR/configs` is a normal git repo that DevHangar creates (`git init`) on first start.
- **Every save is a commit.** This covers editor saves, creating from a Template, forking a Repo Config, and template edits. The commit message is generated, for example `workspace(open-dance-pad): update devcontainer.json` or `template(dotnet-sqlite): create`. Commits use a fixed author: `DevHangar <devhangar@localhost>`.
- **UI:** a History tab on each Detached Config and Template shows the commit list, a diff view, and **Restore this version**. A restore is a new commit, so history is never rewritten.
- **Deleting a workspace** removes its config directory in a commit, so you can still recover it from history.
- **No secrets in the Config Store.** Workspace env vars and credentials live in the DB, never in config files. This keeps the store safe to push later.
- **Materialize mode** (§6.2) copies the config from the store into the repo. The store remains the source of truth, and edits made in the materialized copy can be pulled back in with **Import changes**.
- **Later (M4):** configure a git remote for the Config Store and push it, by hand or on a schedule, to a private repo as a backup. Authentication reuses §7's credentials.

## 7. Git & Credentials

Both methods below are supported, chosen per workspace.

### 7.1 Host SSH agent
- Bind-mount the host's agent socket into DevHangar and point `DEVHANGAR_SSH_AUTH_SOCK` at it. DevHangar assumes no fixed path.
  - On Linux with a systemd user agent, the socket is usually `$XDG_RUNTIME_DIR/ssh-agent.socket` (for example `/run/user/1000/ssh-agent.socket`). The agent has to be running even when nobody is logged in, so enable lingering with `loginctl enable-linger <user>`.
  - Socket permissions: the agent socket is owned by your user, so DevHangar can only use it when it runs as that UID (`user: "<uid>:<docker-gid>"`) or another arrangement that can read the socket. When DevHangar runs as its own system user (the installer default), use HTTPS tokens instead.
  - Other hosts, such as Docker Desktop's `/run/host-services/ssh-auth.sock`, are just a different path in the compose file.
- Alternative with no agent: mount a dedicated deploy key read-only and point `GIT_SSH_COMMAND` at it.
- Clones and pulls run by DevHangar use the agent.
- Inside the workspace container, the VS Code session forwards the client machine's agent automatically, so git push from the editor uses the laptop's keys. Optionally, DevHangar can also mount the host agent into workspace containers for terminal use outside VS Code.
- Store `known_hosts` in `DATA_DIR`. On first clone of a new host, the UI shows the fingerprint and asks you to confirm it (trust on first use).

### 7.2 Stored tokens (PATs)
- A credential record holds the host (`github.com`), username, token and an optional label.
- Encrypt tokens at rest with ASP.NET Core **Data Protection**, with keys persisted to `DATA_DIR/keys`.
- Clone over HTTPS using a short-lived `GIT_ASKPASS` helper. **Never** put the token in the remote URL, because it would be saved in `.git/config`.
- Optional per workspace: inject a git credential helper into the container, so HTTPS push works from inside it.

### 7.3 Git identity
Settings hold a default `user.name` and `user.email`. DevHangar applies them inside containers through a postCreate step, or relies on VS Code copying `.gitconfig` when it attaches. A workspace can override them.

### 7.4 Environment variables

Variables for workspace containers (API tokens such as `CLAUDE_CODE_OAUTH_TOKEN`, `GH_TOKEN`) are set in two scopes: **global** (Settings) and **per workspace**, where a workspace variable replaces a global one of the same name. Each variable can be flagged **secret**: secrets are encrypted with Data Protection, shown masked, and never returned by the API (editing one means typing a new value or leaving the box empty to keep it).

They reach the container two ways, because no single mechanism covers everything:
1. **`devcontainer up --secrets-file`** (a private temporary file, deleted afterwards) so lifecycle commands such as `postCreateCommand` see them. Nothing goes on a command line.
2. **`/etc/profile.d/devhangar-env.sh`**, written as root over `docker exec` standard input (mode 600, owned by the remote user, values single-quoted so the shell treats them literally). Login shells read it, which is how VS Code's environment probe, SSH sessions and the browser terminal pick the variables up. Removing every variable removes the file.

Both happen on every start, rebuild and restart; "Apply now" on the workspace's Environment tab rewrites the file in a running container. Processes already running keep their old environment.

The values are necessarily plaintext inside the container's own filesystem, like any environment variable. They are never written to the repo, the Config Store or the logs.

## 8. Data Model (EF Core / SQLite)

```
Workspace
  Id (guid) · Slug (unique) · DisplayName
  RepoUrl · Branch · CredentialId? → GitCredential
  ConfigSource: Repo | Detached
  MaterializeDetached: bool
  TemplateId? → Template            (origin, informational)
  ContainerId? · ContainerName? · ImageId?   (Id/labels for matching; Name is display only)
  Status: Creating | Cloning | Building | Running | Stopped | Error | Deleting
  StatusMessage?
  CpuLimit? · MemoryLimitMb? · AutoStart: bool
  IdleStopMinutes? (null = inherit global setting; 0 = never)
  DotfilesRepo? · EnvVars (json)
  CreatedAt · LastStartedAt · LastOperationId?

Template
  Id · Name · Description · Tags (json) · Source: User | Official
  Path (dir under DATA_DIR/configs/templates) · CreatedAt · UpdatedAt
  (history lives in the Config Store's git log — not duplicated in the DB)

GitCredential
  Id · Label · Kind: SshAgent | Token
  Host · Username? · EncryptedSecret? · CreatedAt

Operation
  Id · WorkspaceId · Kind: Clone | Up | Stop | Rebuild | Pull | Delete
  State: Queued | Running | Succeeded | Failed | Cancelled
  StartedAt · FinishedAt? · ExitCode? · LogPath · Summary?

Setting (key/value)
  SshHostAlias · DefaultGitName · DefaultGitEmail · DefaultCredentialId · ...
```

Status comes from two sources. DevHangar records intent in the DB, and **Docker events** report reality. A background reconciler listens to Docker's event stream (`start`, `die`, `destroy` filtered by `devhangar.workspace` label) and corrects the DB when a container changes outside DevHangar, for example when you `docker stop` it by hand.

## 9. API Sketch

```
GET    /api/workspaces
POST   /api/workspaces                      { repoUrl, branch?, name?, credentialId?, configSource, templateId?, options }
GET    /api/workspaces/{id}
PATCH  /api/workspaces/{id}                 (name, options, configSource)
DELETE /api/workspaces/{id}?keepFiles=true

POST   /api/workspaces/{id}/start | stop | restart | rebuild?noCache=true | pull
GET    /api/workspaces/{id}/connect         → { vscodeUri, cliCommand, manualSteps }
GET    /api/workspaces/{id}/git             → { branch, dirty, ahead, behind }
GET    /api/workspaces/{id}/config          → effective devcontainer.json (+ source)
PUT    /api/workspaces/{id}/config          (Detached only; validated)
GET    /api/workspaces/{id}/config/history  → commits touching this config
GET    /api/workspaces/{id}/config/history/{sha}        → file contents + diff
POST   /api/workspaces/{id}/config/history/{sha}/restore
GET    /api/workspaces/{id}/ports           → forwarded/exposed ports

GET    /api/operations?workspaceId=
GET    /api/operations/{id}/log
POST   /api/operations/{id}/cancel

GET/POST/PUT/DELETE /api/templates      (+ /history routes, same shape as above)
GET/POST/DELETE     /api/credentials
GET/PUT             /api/settings
GET                 /api/system          → docker info, disk usage, same-path check, versions

SignalR /hubs/events
  WorkspaceStatusChanged(id, status, message)
  OperationLog(operationId, line, stream)
  OperationFinished(operationId, state)
  Stats(id, cpu, memBytes)               (only while a client is subscribed)
```

## 10. Frontend

**Stack:** SvelteKit with Svelte 5, TypeScript, Tailwind CSS and Skeleton (use the current majors at project start). Built with `adapter-static` and served by ASP.NET.

| Route | Purpose |
|---|---|
| `/` | Dashboard: server/Docker stat tiles and a condensed workspace list with quick actions |
| `/workspaces` | Workspace cards with status, git indicator, menu actions and bulk select |
| `/workspaces/new` | Create wizard: repo → config (auto-detected / template / scratch) → options → create |
| `/workspaces/[slug]` | Detail page with tabs: Overview (connect panel, status, stats), Logs (operations), Config (editor), Settings |
| `/templates` | Template library: list, create, edit, import |
| `/settings` | SSH host alias, git identity, credentials, system checks, about |

Notes:
- Generate a typed API client from the backend's OpenAPI doc (ASP.NET's built-in OpenAPI → `openapi-typescript`).
- Log viewer: a virtualized list that renders ANSI colors, auto-scrolls, and can be downloaded.
- Editor: CodeMirror 6 with JSON-schema linting.

## 11. VS Code Connection Details

- Settings hold a **SSH host alias**: the name your clients use in `~/.ssh/config`, for example `macmini`.
- DevHangar builds the URI using VS Code's nested remote authority format: `attached-container+<hex(json{containerName})>` combined with `ssh-remote+<alias>`. It opens at the container's `workspaceFolder`. Because of §5.4, the attach picker and VS Code's window title show `devhangar-<slug>` instead of a generated name.
- **To verify in the M0 spike:** check that the nested URI works on current VS Code. If it doesn't, the first fallback is `dev-container+<hex(json{hostPath, configFile})>@ssh-remote+<alias>`, which also passes Detached Config paths. The manual fallback steps always work.
- **SSH setup guide:** a wizard (the ? button in the connect panel, and Settings) walks through the key, the host details, the `~/.ssh/config` block and a test. With the built-in SSH server it allows the user's own public key, or makes a key and downloads the private half once (the server keeps only the public half); with `DEVHANGAR_SSH_PORT=0` it adds a step that installs the key on the host's `sshd` instead. Commands come from `web/src/lib/ssh-setup.ts` for Linux, macOS and Windows (Windows is untested).
- **Clipboard:** `navigator.clipboard` is unavailable over plain HTTP, which is the normal way to reach DevHangar on a LAN. Copy buttons go through `web/src/lib/clipboard.ts`, which falls back to a selection and `document.execCommand('copy')`.
- Host prerequisites, shown on the Settings page as a checklist:
  - With the built-in SSH server (the default), nothing is needed on the host; see [PORTABLE_DEPLOYMENT.md](PORTABLE_DEPLOYMENT.md) §3.3. With `DEVHANGAR_SSH_PORT=0`, `sshd` must be running on the host (`systemctl enable --now sshd` on Arch).
  - The `docker` CLI is on the SSH user's `PATH`.
  - That user can reach the Docker socket.

## 12. Security Posture

Authentication is a single admin password (see [PORTABLE_DEPLOYMENT.md](PORTABLE_DEPLOYMENT.md) §3.5), on by default and optional to turn off. Either way, be clear about what the deployment means: access to the Docker socket is root-equivalent on the host, so **anyone who can reach the DevHangar UI controls the Mac Mini.**

Even so, DevHangar will:
- Bind to a configurable address. Recommend binding to the Tailscale IP or LAN only, never port-forwarding it to the internet.
- Reject cross-origin requests: strict CORS, and check `Origin`/`Host` on state-changing requests so a malicious web page can't call the API from your browser (DNS rebinding and CSRF).
- Never send tokens back to the UI after they are saved.
- Require the admin password for the API and the hubs (a middleware in front of them). Trusted reverse-proxy headers could be added later.

## 13. Packaging & Deployment

### 13.1 Image (multi-stage)
1. `node` stage: build the SvelteKit app.
2. `dotnet/sdk` stage: `dotnet publish` the API.
3. Runtime stage: `dotnet/aspnet` plus `git`, `openssh-client`, the `docker` CLI and Buildx plugin, `nodejs`, and `@devcontainers/cli` with a pinned version.

Build multi-arch images: `linux/amd64` (primary; the Intel Mac Mini) and `linux/arm64`.

### 13.2 docker-compose.yml (deployment)
```yaml
services:
  devhangar:
    image: ghcr.io/<you>/devhangar:latest
    restart: unless-stopped
    ports:
      - "8080:8080"           # or bind to the Tailscale IP: "100.x.y.z:8080:8080"
    environment:
      PUID: 1000                # runs as this user after fixing ownership; see PORTABLE_DEPLOYMENT.md
      PGID: 1000
      DEVHANGAR_DATA_DIR: /srv/devhangar
      DEVHANGAR_SSH_AUTH_SOCK: /ssh-agent.sock
    volumes:
      - /var/run/docker.sock:/var/run/docker.sock
      - /srv/devhangar:/srv/devhangar                       # same-path rule (§5.2)
      - /run/user/1000/ssh-agent.socket:/ssh-agent.sock  # host-specific; adjust per host
```

Packaging for Unraid, Portainer and plain `docker run` is specified in [PORTABLE_DEPLOYMENT.md](PORTABLE_DEPLOYMENT.md). All host-specific values (data path, socket paths, UID/GID) are compose variables documented in the README. DevHangar's code has no host-specific values.

### 13.3 Host notes
- **Architecture:** DevHangar shows each workspace image's architecture and warns when a container runs under emulation, for example amd64-only images on an arm64 host.
- **Primary host (Intel T2 Mac Mini, Arch):** needs Docker Engine, the Buildx plugin, `sshd`, and a systemd user ssh-agent with lingering enabled. T2-specific kernel and driver setup has no effect on DevHangar.
- **Other engines:** Podman's Docker-compatible socket *may* work, but it is not a target and is not tested. Treat it as a future check.

### 13.4 Self-update

A container cannot replace itself: stopping its own container kills the process doing the work. So DevHangar hands the job to a short-lived **updater** container, published as its own image (`ghcr.io/<owner>/devhangar-updater`) next to the app image.

**Check.** DevHangar asks the registry (the v2 API, anonymous pull token for public images) which digest the running tag points to, and compares it with the digest of the image it is running. No image is downloaded. Checking is on by default and only **notifies**: a badge in the header and a panel in Settings. It never changes anything on its own.

**Update (a button, or opt-in automatic).**
1. Refuse if a workspace operation is running or an update is already in progress.
2. Back up `devhangar.db` (`VACUUM INTO`, newest five kept in `DATA_DIR/backups`).
3. Pull the updater image and start it with the Docker socket and the data directory mounted. It removes itself when done.
4. The updater pulls the app image, renames the old container to `<name>-previous`, stops it, and creates a new container with the same name. The new container is built from the old one's settings (mounts, ports, environment, restart policy, networks, labels), minus anything that only came from the old image, so the new image's own defaults apply.
5. It waits for the new container's `HEALTHCHECK` to pass. **Healthy:** the old container is removed. **Unhealthy, or it fails to start:** the new one is removed, the old one is renamed back and started, and the result is `RolledBack`.
6. The outcome is written to `DATA_DIR/updates/last-update.json` (and `.log`), which the new instance shows in Settings.

Workspaces are separate containers and are not touched. Compose still manages the container's labels, so `docker compose up -d` keeps working; at worst it recreates the container once onto the image that is already there.

**Automatic updates** are off by default. When on, they install only inside a configured window (container-local time), only while no operation is running, and **at most once per image digest**, so a version that gets rolled back is not retried in a loop.

**Limits.** Public registry images only (a private image shows "could not check"). A rollback cannot undo a database migration the new version already ran, which is what the backup is for. Pin a version tag (`:1.4`) to follow only that line.

## 14. DevHangar's Own Dev Environment

The DevHangar repo has its own `.devcontainer/`:

```jsonc
{
  "name": "devhangar-dev",
  "image": "mcr.microsoft.com/devcontainers/dotnet:10.0",
  "features": {
    "ghcr.io/devcontainers/features/node:1": { "version": "lts" },
    "ghcr.io/devcontainers/features/docker-in-docker:2": {}
  },
  "postCreateCommand": "npm i -g @devcontainers/cli && dotnet restore && (cd web && npm ci)",
  "forwardPorts": [5173, 8080],
  "containerEnv": { "DEVHANGAR_DATA_DIR": "/devhangar-data" },
  "customizations": {
    "vscode": {
      "extensions": [
        "ms-dotnettools.csdevkit",
        "svelte.svelte-vscode",
        "bradlc.vscode-tailwindcss",
        "dbaeumer.vscode-eslint",
        "esbenp.prettier-vscode",
        "qwtel.sqlite-viewer"
      ]
    }
  }
}
```

**Why docker-in-docker and not docker-outside-of-docker:** while developing, DevHangar creates and deletes containers all the time. With DinD those containers live in an isolated daemon inside the dev container, so a bug can't remove your real workspaces. The same-path rule (§5.2) is also met automatically, because the daemon and DevHangar see the same filesystem. Testing the real VS Code attach flow needs the deployed image on the host, and that is part of the M0 spike.

### 14.1 Repo layout
```
devhangar/
├── .devcontainer/
├── docs/DESIGN.md                 ← this file
├── src/
│   ├── DevHangar.Api/               # ASP.NET host, endpoints, SignalR, static files
│   ├── DevHangar.Core/              # domain, services (Git, Devcontainer, Docker), operations
│   └── DevHangar.Data/              # EF Core DbContext, migrations
├── tests/
│   ├── DevHangar.Core.Tests/
│   └── DevHangar.Integration.Tests/ # real Docker (DinD), real devcontainer CLI
├── web/                           # SvelteKit app
├── docker/Dockerfile
├── docker-compose.yml             # deployment example
└── DevHangar.sln
```

## 15. Milestones

| # | Milestone | Scope | Done when |
|---|---|---|---|
| **M0** | Spike | Run `devcontainer up` from inside a container against the host socket on the Arch Mac Mini. Confirm: the same-path rule; `--config` with an external path; `docker rename` after `up` (the CLI and VS Code attach still work, and rebuild still finds the container); the VS Code nested SSH+attach URI; VS Code attach shows up as a running exec (for auto-stop); agent socket access from the container with the chosen UID/GID. | Each risk is checked by hand and the notes are written up in `docs/spikes/`. |
| **M1** | MVP | Project skeleton, devcontainer, DB. Create a workspace from a repo with a Repo Config; clone (SSH agent); up, stop, start, delete; labels and readable container names; live operation logs; connect panel. | Can create a workspace for a real repo and open it in VS Code from a laptop, and it shows up as `devhangar-<slug>`. |
| **M2** | Detached Configs + Config Store | Detection, JSON editor plus schema, Templates (user-made), switching config source, materialize mode, drift badge. **Config Store git repo**: commit on save, History tab, diff, restore. | Can run a devcontainer for a repo that has none, `git status` stays clean, and you can roll a config back to an earlier version. |
| **M3** | Credentials & polish | PATs with Data Protection, known_hosts TOFU, git status indicators, pull, rebuild with no cache, reconciler, startup self-checks. | Day-to-day use needs no CLI at all. |
| **M4** | Nice-to-haves | Idle auto-stop (§5.5), auto-start on boot, **Config Store remote + push for backup**, Features picker, official template import, stats, disk usage and prune, ports list, browser terminal (xterm.js + exec), duplicate workspace. | Whichever ones you want most. |
| **M5** | Docker Compose devcontainers | Support `dockerComposeFile` configs: lifecycle across several containers, naming and labels for each service, stopping and deleting the whole compose project, and showing the services in the UI. | A compose-based repo (app + DB) works end to end. |
| **M6** | Self-update | Release images published to GHCR by CI (app and updater), update check and notification, one-click update through the updater helper with health check and rollback, opt-in automatic updates (§13.4). | Click Update in Settings and DevHangar comes back on the new image; a broken image rolls back by itself. |
| **Later** | Ideas | Git worktrees (several branches per clone), auth middleware, Podman check, configurable auto-stop policies, code-server in the browser. | — |

## 16. Decisions Log

| # | Question | Decision |
|---|---|---|
| 1 | Docker runtime on the host | **Agnostic.** Primary target is native Docker Engine on Linux (Arch on an Intel T2 Mac Mini). Everything host-specific (paths, sockets, UID/GID) is configuration, checked by startup self-checks. |
| 2 | One workspace, many branches? | **One clone and one branch per workspace** for now. Worktrees are listed under Later. |
| 3 | Compose-based devcontainers | **Deferred to M5.** |
| 4 | Container naming | **Readable names** (`devhangar-<slug>`) set by `docker rename` after `up`. **Labels** with GUIDs are used for all matching in code (§5.4). |
| 5 | Auto-stop policy | **Off by default.** When on: no running execs and CPU < 2% for N minutes (§5.5). Can become configurable later. |
| 6 | Version Detached Configs? | **Yes, in M2,** using a local git repo (the Config Store). Pushing to a private remote for backup in M4 (§6.5). |
| 7 | Name | **DevHangar.** |

## 17. Open Questions

1. **Container hostname:** also set the hostname to the slug? This is harmless for image-based configs but needs config injection. It could be done only for Detached Configs, where DevHangar controls the JSON.
2. **Rename collisions with stale containers:** if a container named `devhangar-<slug>` already exists but isn't labeled as DevHangar's, should DevHangar add a suffix (current plan) or offer to remove it?
3. **Config Store commit granularity:** one commit per save (current plan), or squash rapid edits made within a short window so history stays readable?
