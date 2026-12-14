# Portable Deployment — Spec

> Make the DevHangar image self-contained, so it runs from an Unraid or Portainer template (or plain `docker run`) with no install script, no host user to create and no host SSH setup.

| | |
|---|---|
| **Status** | Draft v0.1 |
| **Date** | 2026-12-14 |
| **Relates to** | [DESIGN.md](DESIGN.md) §5.2 (same-path rule), §7 (credentials), §11 (VS Code connection), §12 (security), §13 (packaging) |

---

## 1. Problem

`scripts/install.sh` is currently what makes DevHangar work. It:

1. creates a host user and fixes ownership and permissions on the data directory;
2. looks up the docker group id;
3. finds the host's ssh-agent socket;
4. writes `.env` and fetches the compose file.

A template (Unraid XML, Portainer stack) cannot run a script. The goal is that **every host-specific fact is either detected by the container or entered as a template field.** The install script then becomes an optional convenience, not a requirement.

Connecting VS Code also depends on the host's own `sshd` and on the user editing `~/.ssh/config`. That is the other piece to remove.

## 2. Goals and non-goals

**Goals**
- Run correctly from a template with only: image, port, data path, and (optionally) `PUID`/`PGID`.
- No dependency on the host's ssh-agent, `sshd` or user accounts.
- Connecting VS Code from a new PC needs only the DevHangar UI.
- Safe enough to publish: the UI is not open to anyone on the network.

**Non-goals**
- Writing the Unraid or Portainer templates themselves (later; this spec only makes the image ready).
- Multi-user accounts. One admin password is enough.
- Automatic detection of the host path (§3.4 is a manual setting).

## 3. Design

### 3.1 Runtime user: `PUID` / `PGID`

The image starts as root. The entrypoint then:

1. Reads `PUID` and `PGID` (default `1000:1000`; Unraid users set `99:100`).
2. Creates the passwd and group entries for that id. (The `chmod 666 /etc/passwd` in the Dockerfile stays, for the explicit-user mode below.)
3. Creates `HOME` (`$DEVHANGAR_DATA_DIR/home` by default) and `chown`s the data directory, but only the top level and anything not already owned correctly, so a large clone tree is not walked on every start.
4. Runs `stat` on `/var/run/docker.sock` and adds that gid as a supplementary group for the user, so `DOCKER_GID` is not needed.
5. Drops privileges with `setpriv` and `exec`s the app (and `sshd`, §3.3).

Compatibility: if the container is started with an explicit `user: "uid:gid"` (today's compose file), the entrypoint is not root, skips steps 3–5 and behaves as it does now. Existing installs keep working.

### 3.2 Git over SSH: app-managed keys

The host agent mount becomes optional. DevHangar manages its own keys:

- New credential kind **`SshKey`** next to `SshAgent` and `Token`. The UI has a **Generate key** button (ed25519), and shows the public key with a copy button and a link to the GitHub/GitLab "add key" page.
- Private keys are stored encrypted in the database (Data Protection, like tokens), with the public key beside them. For each git command the key is written to a mode-600 file under `DATA_DIR/tmp`, used with `GIT_SSH_COMMAND="ssh -i <key> -o IdentitiesOnly=yes ..."`, and deleted afterwards.
- An existing key can also be pasted in (import).
- The existing known_hosts trust-on-first-use flow is unchanged.
- `SshAgent` stays supported for people who mount a socket. The startup self-check only warns about the socket when it is configured.

### 3.3 Embedded SSH server (VS Code connection)

DevHangar runs its own `sshd` inside the container. It is separate from the host's `sshd`.

```
Your PC ──SSH :2222──▶ sshd in DevHangar ──docker.sock──▶ workspace container
```

- **Process.** The `openssh-server` package is added to the image. The app (or the entrypoint) starts `sshd -D -e -f <generated config>` as the unprivileged runtime user, on port **2222** (`DEVHANGAR_SSH_PORT`; `0` disables it). Because it is not root it can only log in as that one user, which is all that is needed.
- **Config (generated into `DATA_DIR/ssh/sshd_config`).** Key-only login (`PasswordAuthentication no`), `AuthorizedKeysFile DATA_DIR/ssh/authorized_keys`, `HostKey DATA_DIR/ssh/host_ed25519` (generated once, so fingerprints survive updates), `AllowTcpForwarding yes` (VS Code needs it), `UsePAM no`.
- **Login user.** The runtime user's passwd shell changes from `nologin` to `/bin/bash`. The user's `docker` CLI and `devcontainer` are on the default `PATH`.
- **VS Code server.** Remote-SSH installs it under `HOME`, which is why `HOME` must be persistent (the data directory's `home` by default).
- **Keys in the UI.** A **Connect VS Code** panel in Settings lists authorized public keys (label, fingerprint, added date), with add and remove. The file is rewritten atomically.
- **Config snippet.** The panel shows a ready-to-paste block for the PC's `~/.ssh/config`. The host is taken from the browser's current hostname, and can be overridden:

  ```
  Host devhangar
      HostName <host>
      Port 2222
      User <runtime user>
      IdentityFile ~/.ssh/<your key>
  ```

  A PC key can also be generated in the browser, so a new PC does not need `ssh-keygen` (the private key is shown once, for download; the public half is added automatically).
- **Mode.** There is no separate switch. An empty **SSH host alias** means the built-in server (alias `devhangar`); a filled-in alias is used as given, which is the host's own `sshd` as before. `DEVHANGAR_SSH_PORT=0` turns the built-in server off.

The one-click `vscode://` link still uses the alias (`devhangar` by default, editable).

> **Security note.** The Docker socket is root-equivalent on the host, so anyone with a key here has the same power as anyone with the web UI. The embedded server separates DevHangar from the user's own accounts, but it does not reduce the blast radius. It is also covered by authentication (§3.5).

### 3.4 Same-path rule: host path override

The existing startup self-check (DESIGN §5.2) stays. For templates that cannot mount the data directory at the same path on both sides, there is an override:

- **`DEVHANGAR_HOST_DATA_DIR`**: the data directory's path *on the host*. **`DEVHANGAR_DATA_DIR`** is then the path of the mount *inside* the container.
- **Mechanism.** The entrypoint makes the host path exist inside the container as a link to the real mount (`ln -s <mount> <host path>`) and runs DevHangar with the host path as its data directory. Nothing is rewritten: every path handed to Docker and the devcontainer CLI is already the host's path, and it also resolves in the container.
- **Why a link and not path rewriting.** Rewriting only the main workspace mount would leave `${localWorkspaceFolder}` mounts in a `devcontainer.json`, Compose-relative paths and the updater's data mount pointing at the wrong place. With the link they all work.
- **Needs the root start** (`PUID`/`PGID`), because creating the link needs it. A container started with an explicit user ignores the variable and says so in its log.
- **Verified** with the real devcontainer CLI: the workspace is bind-mounted from the host path, a `${localWorkspaceFolder}/marker` mount resolves, and the self-check passes. `docker/test-entrypoint.sh` covers the entrypoint side.

### 3.5 Authentication

Today there is no login (DESIGN §12). That is acceptable for a script install that binds to a Tailscale IP, but not for a template that exposes a Docker-socket-controlling UI on a LAN.

Design: **one admin password, checked by middleware, session cookie.**

- **Setting it.**
  - If `DEVHANGAR_ADMIN_PASSWORD` is set, that is the password. Templates can generate or prompt for it.
  - Otherwise, on first start DevHangar prints a **one-time setup token** to the container log. The first visit to the UI shows "Set a password", which asks for the token and then the new password. This stops a stranger who reaches the port first from claiming the instance.
- **Storage.** A hash only (ASP.NET `PasswordHasher`), in the settings table. Never the plain value.
- **Session.** HttpOnly, SameSite=Strict cookie. Mutating requests are already checked for `Origin`/`Host`.
- **Covers.** The API, the browser terminal websocket, and the SSH key management.
- **Opt-out.** `DEVHANGAR_AUTH=disabled` keeps today's behavior, for people behind a reverse proxy that authenticates or on a private network.
- **Forgot the password.** Start the container with `DEVHANGAR_RESET_PASSWORD=1` once; it prints a new setup token.

### 3.6 Self-update off by default

`DEVHANGAR_SELF_UPDATE` (default **`false`**). When false, the update *check* and the "new version" badge still work, but the Update button and automatic updates are hidden, and the UI says to update through Unraid, Portainer, Watchtower or compose. Set to `true` for DIY installs. The install script and the example compose file set it to `true`, so today's behavior is unchanged for them.

## 4. Configuration reference (after this work)

| Variable | Default | Purpose |
|---|---|---|
| `DEVHANGAR_DATA_DIR` | required | Data directory; mount at the same path on the host (§3.4) |
| `DEVHANGAR_HOST_DATA_DIR` | unset | Host path, if it must differ from the container path |
| `PUID` / `PGID` | `1000` / `1000` | Runtime user and group |
| `HOME` | `$DEVHANGAR_DATA_DIR/home` | Persistent home (docker config, VS Code server) |
| `DEVHANGAR_SSH_PORT` | `2222` | Embedded `sshd` port; `0` disables it |
| `DEVHANGAR_ADMIN_PASSWORD` | unset | Admin password; if unset, first-run setup token |
| `DEVHANGAR_AUTH` | `required` | `disabled` turns the login off |
| `DEVHANGAR_SELF_UPDATE` | `false` | Allow in-app updates |
| `DEVHANGAR_BIND` | `0.0.0.0` | Compose only; a template uses its port mapping instead |
| `SSH_AGENT_SOCKET` | unset | Optional host agent for `SshAgent` credentials |
| `DOCKER_GID` | — | Removed (detected from the socket) |

Minimal template: image, port 8080, port 2222, `/var/run/docker.sock`, the data path (same on both sides), `PUID`, `PGID`, optional `DEVHANGAR_ADMIN_PASSWORD`.

## 5. Phases

| # | Phase | Scope | Done when |
|---|---|---|---|
| **P1** | Runtime user *(built)* | `PUID`/`PGID`, socket gid detection, privilege drop, `DEVHANGAR_SELF_UPDATE`, trimmed compose file and README | `docker run` with only image, port, socket, data mount and `PUID`/`PGID` works, with correct file ownership on the host. |
| **P2** | Managed git keys *(built)* | `SshKey` credential kind, generate and import, public key display, agent made optional | Clone a private repo over SSH with no agent mounted. |
| **P3** | Authentication *(built)* | Password hash, setup token, session middleware, websocket coverage, opt-out, reset | The UI and API reject unauthenticated requests; setup works from a fresh container; `DEVHANGAR_AUTH=disabled` restores today's behavior. |
| **P4** | Embedded SSH *(built)* | `sshd` supervision, generated config and host key, authorized-key management, config snippet, mode setting | From a PC with no prior setup: add a key in the UI, paste the snippet, and open a workspace in VS Code. |
| **P5** | Path override *(built)* | `DEVHANGAR_HOST_DATA_DIR` through a link made by the entrypoint (§3.4) | A workspace runs with different host and container paths. |
| **P6** | Templates *(drafts in `deploy/`, untested on the platforms)* | Unraid XML and Portainer template, outside this repo or under `deploy/` | Install from each, with no script. |

P1–P3 are independent of the SSH decisions. P4 needs a short spike first (below).

## 6. Risks and spikes

1. **Embedded sshd + Remote-SSH + attach.** Confirm that VS Code Remote-SSH connects to a non-root `sshd` in the container, installs its server under `HOME`, and that Dev Containers attach works through the container's Docker CLI. Also confirm the nested `vscode://` link with an alias that has a non-default port (the port lives in the config snippet, not the link).
2. **Image compatibility.** The VS Code server needs glibc, `tar` and `curl` or `wget` on the remote. The Debian-based base image likely has them, but this must be checked.
3. **Path override.** Resolved by the link approach (§3.4); Compose-based devcontainers (M5) are not tested with it.
4. **Upgrading existing installs.** Auth defaults to required, so the first start after upgrade shows the setup screen. The install script and compose file should print a note, or set `DEVHANGAR_AUTH=disabled` explicitly for existing installs. To decide.
5. **Unraid specifics.** Unraid's default `99:100` user and its `/mnt/user` shfs paths with bind mounts and Docker. Test on real hardware before publishing.

## 7. Decisions

1. The built-in `sshd` can only be disabled through configuration (`DEVHANGAR_SSH_PORT=0`), not from the UI.
2. Where per-PC key generation lives in the UI is left to the implementation (Settings, or also first run).
3. Auth defaults do not depend on the bind address for now. It may become an improvement later.
