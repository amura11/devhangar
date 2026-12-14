#!/usr/bin/env bash
# Guided installer for DevHangar. Asks where things go (with defaults), writes .env,
# fetches docker-compose.yml, creates the data directory and optionally starts it.
#
#   curl -fsSL https://raw.githubusercontent.com/amura11/devhangar/main/scripts/install.sh | bash
#
# Options:  --yes        accept every default without asking
#           --no-start   write the files but do not run docker compose
# Every answer can also be preset with an environment variable, for example
#   DEVHANGAR_INSTALL_DIR=/opt/devhangar DEVHANGAR_DATA_DIR=/srv/devhangar ./install.sh --yes
set -euo pipefail

REPO_RAW="${DEVHANGAR_RAW_URL:-https://raw.githubusercontent.com/amura11/devhangar/${DEVHANGAR_REF:-main}}"
ASSUME_YES=false
START=true

for argument in "$@"; do
  case "$argument" in
    --yes | -y) ASSUME_YES=true ;;
    --no-start) START=false ;;
    --help | -h)
      sed -n '2,11p' "$0" | sed 's/^# \{0,1\}//'
      exit 0
      ;;
    *)
      echo "Unknown option: $argument" >&2
      exit 1
      ;;
  esac
done

say() {
  printf '%s\n' "$*"
}

fail() {
  printf 'Error: %s\n' "$*" >&2
  exit 1
}

# Reads from the terminal so the script also works when piped from curl.
ask() {
  local name="$1" prompt="$2" default="$3" reply=""

  if [[ -n "${!name:-}" ]]; then
    default="${!name}"
  fi

  if [[ "$ASSUME_YES" == true ]]; then
    printf -v "$name" '%s' "$default"
    return
  fi

  read -r -p "$prompt [$default]: " reply </dev/tty || true
  printf -v "$name" '%s' "${reply:-$default}"
}

confirm() {
  local prompt="$1" default="$2" reply=""

  if [[ "$ASSUME_YES" == true ]]; then
    [[ "$default" == y ]]
    return
  fi

  read -r -p "$prompt [$default]: " reply </dev/tty || true
  reply="${reply:-$default}"
  [[ "$reply" =~ ^[Yy] ]]
}

# Runs a command, falling back to sudo when the current user lacks permission.
privileged() {
  if "$@" 2>/dev/null; then
    return
  fi

  say "  (needs elevated permission: sudo $*)"
  sudo "$@"
}

require_absolute() {
  [[ "$2" == /* ]] || fail "$1 must be an absolute path, got '$2'"
}

command -v docker >/dev/null 2>&1 || fail "Docker is not installed. See https://docs.docker.com/engine/install/"
docker compose version >/dev/null 2>&1 || fail "The Docker Compose plugin is missing (docker compose)."

current_uid="$(id -u)"
docker_gid="$(getent group docker | cut -d: -f3 || true)"

default_socket="/run/user/${current_uid}/ssh-agent.socket"
if [[ -S "${XDG_RUNTIME_DIR:-/nonexistent}/ssh-agent.socket" ]]; then
  default_socket="${XDG_RUNTIME_DIR}/ssh-agent.socket"
elif [[ -n "${SSH_AUTH_SOCK:-}" && -S "$SSH_AUTH_SOCK" ]]; then
  default_socket="$SSH_AUTH_SOCK"
fi

say "DevHangar installer"
say "-------------------"
say "Press Enter to accept the value in brackets."
say ""

DEVHANGAR_INSTALL_DIR="${DEVHANGAR_INSTALL_DIR:-}"
ask DEVHANGAR_INSTALL_DIR "Where should the compose file and .env live?" "/opt/devhangar"

DEVHANGAR_DATA_DIR="${DEVHANGAR_DATA_DIR:-}"
ask DEVHANGAR_DATA_DIR "Data directory (database, clones, configs; back this up)" "/srv/devhangar"

DEVHANGAR_UID="${DEVHANGAR_UID:-}"
ask DEVHANGAR_UID "User id to run as" "$current_uid"

DOCKER_GID="${DOCKER_GID:-}"
ask DOCKER_GID "Group id of the docker group" "${docker_gid:-999}"

DEVHANGAR_BIND="${DEVHANGAR_BIND:-}"
ask DEVHANGAR_BIND "Address to listen on (use your LAN or Tailscale IP; there is no login)" "0.0.0.0"

SSH_AGENT_SOCKET="${SSH_AGENT_SOCKET:-}"
ask SSH_AGENT_SOCKET "SSH agent socket on this host" "$default_socket"

DEVHANGAR_IMAGE="${DEVHANGAR_IMAGE:-}"
ask DEVHANGAR_IMAGE "Image to run (the tag is also the update channel)" "ghcr.io/amura11/devhangar:latest"

require_absolute "Install directory" "$DEVHANGAR_INSTALL_DIR"
require_absolute "Data directory" "$DEVHANGAR_DATA_DIR"
require_absolute "SSH agent socket" "$SSH_AGENT_SOCKET"

[[ "$DEVHANGAR_UID" =~ ^[0-9]+$ ]] || fail "User id must be a number"
[[ "$DOCKER_GID" =~ ^[0-9]+$ ]] || fail "Docker group id must be a number"

say ""
say "Creating directories"
privileged mkdir -p "$DEVHANGAR_INSTALL_DIR" "$DEVHANGAR_DATA_DIR"
privileged chown "$current_uid" "$DEVHANGAR_INSTALL_DIR"
privileged chown "$DEVHANGAR_UID" "$DEVHANGAR_DATA_DIR"

compose_file="$DEVHANGAR_INSTALL_DIR/docker-compose.yml"
env_file="$DEVHANGAR_INSTALL_DIR/.env"
script_dir=""
if [[ -f "${BASH_SOURCE[0]:-}" ]]; then
  script_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
fi

say "Fetching docker-compose.yml"
if [[ -n "$script_dir" && -f "$script_dir/../docker-compose.yml" ]]; then
  cp "$script_dir/../docker-compose.yml" "$compose_file"
else
  curl -fsSL "$REPO_RAW/docker-compose.yml" -o "$compose_file" \
    || fail "Could not download $REPO_RAW/docker-compose.yml (is the repository private? Copy the file by hand)."
fi

if [[ -f "$env_file" ]]; then
  backup="$env_file.bak.$(date +%Y%m%d%H%M%S)"
  cp "$env_file" "$backup"
  say "Existing .env saved as $backup"
fi

say "Writing $env_file"
umask 077
cat >"$env_file" <<ENV
# Written by scripts/install.sh. Edit freely.
DEVHANGAR_DATA_DIR=$DEVHANGAR_DATA_DIR
DEVHANGAR_UID=$DEVHANGAR_UID
DOCKER_GID=$DOCKER_GID
DEVHANGAR_BIND=$DEVHANGAR_BIND
SSH_AGENT_SOCKET=$SSH_AGENT_SOCKET
DEVHANGAR_IMAGE=$DEVHANGAR_IMAGE
ENV

say ""
if [[ ! -S "$SSH_AGENT_SOCKET" ]]; then
  say "Warning: $SSH_AGENT_SOCKET is not a socket yet."
  say "  Docker would create a directory there and git over SSH would not work."
  say "  Start an SSH agent (on a headless host: loginctl enable-linger \$USER and a systemd user ssh-agent),"
  say "  or edit SSH_AGENT_SOCKET in $env_file before starting."
  say ""
fi

if [[ "$START" == true ]] && confirm "Pull the image and start DevHangar now?" "y"; then
  cd "$DEVHANGAR_INSTALL_DIR"
  docker compose pull
  docker compose up -d

  shown_host="$DEVHANGAR_BIND"
  if [[ "$shown_host" == "0.0.0.0" ]]; then
    shown_host="$(hostname -I 2>/dev/null | awk '{print $1}')"
    shown_host="${shown_host:-localhost}"
  fi

  say ""
  say "DevHangar is starting: http://$shown_host:8080"
  say "Next: open Settings and set the SSH host alias."
else
  say "Done. Start it with:"
  say "  cd $DEVHANGAR_INSTALL_DIR && docker compose up -d"
fi
