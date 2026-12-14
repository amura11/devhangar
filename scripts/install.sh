#!/usr/bin/env bash
# Guided installer for DevHangar. Asks where things go (with defaults), writes .env,
# fetches docker-compose.yml, sets up the user that owns the data directory and optionally starts it.
# It is safe to run again: it reuses existing users and repairs ownership and permissions of the data directory.
#
#   curl -fsSL https://raw.githubusercontent.com/amura11/devhangar/main/scripts/install.sh | bash
#
# Options:  --yes        accept every default without asking
#           --no-start   write the files but do not run docker compose
# Every answer can also be preset with an environment variable, for example
#   DEVHANGAR_INSTALL_DIR=/opt/devhangar DEVHANGAR_DATA_DIR=/srv/devhangar ./install.sh --yes
#
# DevHangar runs as its own user (default: a system user named "devhangar", created if missing).
#   DEVHANGAR_USER=name           run as this user instead (an existing user is used as it is)
#   DEVHANGAR_UID=1500            user id for a newly created user (default: the system picks one)
#   DEVHANGAR_ADD_TO_GROUP=y|n    add you to that user's group so you can edit the data directory
#   DEVHANGAR_CREATE_HOME=y|n     create a home for the user inside the data directory (default: y)
set -euo pipefail

REPO_RAW="${DEVHANGAR_RAW_URL:-https://raw.githubusercontent.com/amura11/devhangar/${DEVHANGAR_REF:-main}}"
ASSUME_YES=false
START=true

for argument in "$@"; do
  case "$argument" in
    --yes | -y) ASSUME_YES=true ;;
    --no-start) START=false ;;
    --help | -h)
      sed -n '2,17p' "$0" | sed 's/^# \{0,1\}//'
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

run_as_root() {
  if [[ "$(id -u)" == 0 ]]; then
    "$@"
  else
    sudo "$@"
  fi
}

user_exists() {
  getent passwd "$1" >/dev/null
}

group_exists() {
  getent group "$1" >/dev/null
}

# Creates the system user that DevHangar runs as. Its uid is DEVHANGAR_UID when given.
create_service_user() {
  command -v useradd >/dev/null 2>&1 || fail "useradd is not available. Create the user '$DEVHANGAR_USER' yourself and run this again."

  local no_login_shell
  no_login_shell="$(command -v nologin || echo /usr/sbin/nologin)"

  local options=(--system --no-create-home --shell "$no_login_shell")

  if [[ -n "$DEVHANGAR_UID" ]]; then
    options+=(--uid "$DEVHANGAR_UID")
  fi

  if [[ -n "$DEVHANGAR_HOME" ]]; then
    options+=(--home-dir "$DEVHANGAR_HOME")
  fi

  if group_exists "$DEVHANGAR_USER"; then
    options+=(--gid "$DEVHANGAR_USER")
  else
    options+=(--user-group)
  fi

  say "Creating system user '$DEVHANGAR_USER'"
  privileged useradd "${options[@]}" "$DEVHANGAR_USER"
}

# Sets DEVHANGAR_UID, SERVICE_GID and SERVICE_GROUP from the user, creating the user when it is missing.
resolve_service_user() {
  if user_exists "$DEVHANGAR_USER"; then
    local existing_uid
    existing_uid="$(id -u "$DEVHANGAR_USER")"

    if [[ -n "$DEVHANGAR_UID" && "$DEVHANGAR_UID" != "$existing_uid" ]]; then
      fail "User '$DEVHANGAR_USER' already exists with id $existing_uid, not $DEVHANGAR_UID. Choose another name or leave the id empty."
    fi

    DEVHANGAR_UID="$existing_uid"
    say "Using existing user '$DEVHANGAR_USER' (uid $DEVHANGAR_UID)"
  else
    create_service_user
    DEVHANGAR_UID="$(id -u "$DEVHANGAR_USER")"
  fi

  SERVICE_GID="$(id -g "$DEVHANGAR_USER")"
  SERVICE_GROUP="$(id -gn "$DEVHANGAR_USER")"
}

# Prints every path under the data directory that is not owned by the user and group, or that the group cannot
# read and write. Directories also need the setgid bit so new files inherit the group.
list_unfit_paths() {
  {
    run_as_root find "$DEVHANGAR_DATA_DIR" \
      \( ! -user "$DEVHANGAR_UID" \
      -o ! -group "$SERVICE_GID" \
      -o \( -type d ! -perm -2770 \) \
      -o \( -type f ! -perm -660 \) \) \
      -print 2>/dev/null || true
  }
}

repair_data_directory() {
  run_as_root chown -R -h "$DEVHANGAR_UID:$SERVICE_GID" "$DEVHANGAR_DATA_DIR"
  run_as_root find "$DEVHANGAR_DATA_DIR" -type d -exec chmod g+rwxs {} +
  run_as_root find "$DEVHANGAR_DATA_DIR" -type f -exec chmod g+rw {} +
}

# The home lives in the data directory because that is mounted into the container at the same path.
# Created owned by the service user, so it does not count as a path that needs repair.
create_home_directory() {
  if [[ -z "$DEVHANGAR_HOME" || -d "$DEVHANGAR_HOME" ]]; then
    return
  fi

  say "Creating home directory $DEVHANGAR_HOME"
  run_as_root install -d -o "$DEVHANGAR_UID" -g "$SERVICE_GID" -m 2770 "$DEVHANGAR_HOME"
}

ensure_data_directory() {
  local existed=true

  if [[ ! -d "$DEVHANGAR_DATA_DIR" ]]; then
    existed=false
    privileged mkdir -p "$DEVHANGAR_DATA_DIR"
  fi

  create_home_directory

  local unfit
  unfit="$(list_unfit_paths)"

  if [[ -z "$unfit" ]]; then
    say "Data directory ownership and permissions are correct"
    return
  fi

  if [[ "$existed" == true ]]; then
    local count
    count="$(printf '%s\n' "$unfit" | wc -l)"

    say "$count path(s) in $DEVHANGAR_DATA_DIR are not owned by $DEVHANGAR_USER:$SERVICE_GROUP or not group-writable, for example:"
    printf '%s\n' "$unfit" | head -n 5 | sed 's/^/  /'

    if ! confirm "Fix ownership and permissions (chown -R $DEVHANGAR_UID:$SERVICE_GID, group read/write)?" "y"; then
      say "Left as it is. DevHangar may not be able to write to its data directory."
      return
    fi
  fi

  say "Setting ownership and permissions on $DEVHANGAR_DATA_DIR"
  repair_data_directory
}

offer_group_membership() {
  if [[ "$LOGIN_USER" == root || "$LOGIN_UID" == "$DEVHANGAR_UID" ]]; then
    return
  fi

  local groups
  groups="$(id -nG "$LOGIN_USER")"

  if [[ " $groups " == *" $SERVICE_GROUP "* ]]; then
    say "$LOGIN_USER is already in the $SERVICE_GROUP group"
    return
  fi

  local answer="${DEVHANGAR_ADD_TO_GROUP:-}"

  if [[ "$answer" == n ]]; then
    return
  fi

  if [[ "$answer" == y ]] || confirm "Add $LOGIN_USER to the $SERVICE_GROUP group so you can read and edit files in $DEVHANGAR_DATA_DIR?" "y"; then
    privileged usermod -aG "$SERVICE_GROUP" "$LOGIN_USER"
    say "Added $LOGIN_USER to $SERVICE_GROUP. Log out and back in for it to apply."
  fi
}

warn_about_ssh_agent() {
  if [[ ! -S "$SSH_AGENT_SOCKET" ]]; then
    say "Warning: $SSH_AGENT_SOCKET is not a socket yet."
    say "  Docker would create a directory there and git over SSH would not work."
    say "  Start an SSH agent (on a headless host: loginctl enable-linger \$USER and a systemd user ssh-agent),"
    say "  or edit SSH_AGENT_SOCKET in $env_file before starting."
    say ""
    return
  fi

  local socket_owner
  socket_owner="$(stat -c %u "$SSH_AGENT_SOCKET")"

  if [[ "$socket_owner" != "$DEVHANGAR_UID" ]]; then
    say "Note: $SSH_AGENT_SOCKET belongs to uid $socket_owner, but DevHangar runs as $DEVHANGAR_USER (uid $DEVHANGAR_UID),"
    say "  so it cannot use that agent. Clone private repositories over HTTPS with an access token instead,"
    say "  or run DevHangar as the user that owns the agent (DEVHANGAR_USER=<name>)."
    say ""
  fi
}

command -v docker >/dev/null 2>&1 || fail "Docker is not installed. See https://docs.docker.com/engine/install/"
docker compose version >/dev/null 2>&1 || fail "The Docker Compose plugin is missing (docker compose)."

LOGIN_USER="${SUDO_USER:-$(id -un)}"
LOGIN_UID="$(id -u "$LOGIN_USER")"

default_socket="/run/user/${LOGIN_UID}/ssh-agent.socket"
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

DEVHANGAR_USER="${DEVHANGAR_USER:-}"
ask DEVHANGAR_USER "User to run DevHangar as (created as a system user if it does not exist)" "devhangar"

DEVHANGAR_UID="${DEVHANGAR_UID:-}"
if ! user_exists "$DEVHANGAR_USER"; then
  ask DEVHANGAR_UID "User id for the new user (empty lets the system choose)" ""
fi

DEVHANGAR_HOME=""
if [[ "${DEVHANGAR_CREATE_HOME:-}" == y ]] || { [[ "${DEVHANGAR_CREATE_HOME:-}" != n ]] && confirm "Create a home directory for the user in the data directory (keeps docker logins and tool config across restarts)?" "y"; }; then
  DEVHANGAR_HOME="$DEVHANGAR_DATA_DIR/home"
fi

DEVHANGAR_BIND="${DEVHANGAR_BIND:-}"
ask DEVHANGAR_BIND "Address to listen on (use your LAN or Tailscale IP; there is no login)" "0.0.0.0"

USE_SSH_AGENT=false
if [[ -n "${SSH_AGENT_SOCKET:-}" ]] || confirm "Use this host's SSH agent for git over SSH? (No: add an SSH key in the UI instead)" "n"; then
  USE_SSH_AGENT=true
  ask SSH_AGENT_SOCKET "SSH agent socket on this host" "$default_socket"
fi

DEVHANGAR_IMAGE="${DEVHANGAR_IMAGE:-}"
ask DEVHANGAR_IMAGE "Image to run (the tag is also the update channel)" "ghcr.io/amura11/devhangar:latest"

require_absolute "Install directory" "$DEVHANGAR_INSTALL_DIR"
require_absolute "Data directory" "$DEVHANGAR_DATA_DIR"
if [[ "$USE_SSH_AGENT" == true ]]; then
  require_absolute "SSH agent socket" "$SSH_AGENT_SOCKET"
fi

[[ -z "$DEVHANGAR_UID" || "$DEVHANGAR_UID" =~ ^[0-9]+$ ]] || fail "User id must be a number"

say ""
resolve_service_user

say ""
say "Creating directories"
privileged mkdir -p "$DEVHANGAR_INSTALL_DIR"
privileged chown "$LOGIN_UID" "$DEVHANGAR_INSTALL_DIR"
ensure_data_directory
offer_group_membership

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

agent_file="$DEVHANGAR_INSTALL_DIR/docker-compose.ssh-agent.yml"
if [[ "$USE_SSH_AGENT" == true ]]; then
  say "Fetching docker-compose.ssh-agent.yml"
  if [[ -n "$script_dir" && -f "$script_dir/../docker-compose.ssh-agent.yml" ]]; then
    cp "$script_dir/../docker-compose.ssh-agent.yml" "$agent_file"
  else
    curl -fsSL "$REPO_RAW/docker-compose.ssh-agent.yml" -o "$agent_file" \
      || fail "Could not download $REPO_RAW/docker-compose.ssh-agent.yml."
  fi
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
PUID=$DEVHANGAR_UID
PGID=$SERVICE_GID
DEVHANGAR_HOME=$DEVHANGAR_HOME
DEVHANGAR_SELF_UPDATE=true
DEVHANGAR_BIND=$DEVHANGAR_BIND
DEVHANGAR_IMAGE=$DEVHANGAR_IMAGE
ENV

if [[ "$USE_SSH_AGENT" == true ]]; then
  cat >>"$env_file" <<ENV
SSH_AGENT_SOCKET=$SSH_AGENT_SOCKET
COMPOSE_FILE=docker-compose.yml:docker-compose.ssh-agent.yml
ENV
fi

if [[ "$(id -u)" == 0 ]]; then
  chown "$LOGIN_UID" "$compose_file" "$env_file"
  [[ -f "$agent_file" ]] && chown "$LOGIN_UID" "$agent_file"
fi

say ""
if [[ "$USE_SSH_AGENT" == true ]]; then
  warn_about_ssh_agent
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
  say "Next: open Settings, add an SSH key or token under Git credentials, and set the SSH host alias."
else
  say "Done. Start it with:"
  say "  cd $DEVHANGAR_INSTALL_DIR && docker compose up -d"
fi
