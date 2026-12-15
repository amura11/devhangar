#!/bin/sh
# Two ways to start:
#
#   As root (the default for templates): PUID and PGID say who to run as. The entrypoint makes sure that user
#   exists, owns the data directory, can reach the Docker socket and has a writable home, then drops privileges.
#
#   As a given user ("user: uid:gid" in compose, or docker run --user): nothing can be changed, so it only
#   works around the problems below and runs as that user.
#
# A user given that way usually has no entry in the image's /etc/passwd. Tools that look up the current user then fail: the devcontainer
# CLI runs `id -u -n` and ssh refuses to run with "No user exists for uid". So add entries for the
# current uid and gid when they are missing, then start the app.
#
# Docker also gives such a user HOME=/, which it cannot write to, and the docker CLI and buildx fail
# with "mkdir /.docker: permission denied". So make sure HOME is a directory the user can write to.
set -eu

PASSWD_FILE="${DEVHANGAR_PASSWD_FILE:-/etc/passwd}"
GROUP_FILE="${DEVHANGAR_GROUP_FILE:-/etc/group}"

current_uid="$(id -u)"
current_gid="$(id -g)"

DOCKER_SOCKET="${DEVHANGAR_DOCKER_SOCKET:-/var/run/docker.sock}"

# The group entry is called "docker" for a given user (its gid is normally the host docker group)
# and "devhangar" when PUID/PGID are used.
GROUP_BASE_NAME=docker

# Files DevHangar creates are shared with the host group that owns the data directory.
umask 0002

has_user() {
  awk -F: -v id="$1" '$3 == id { found = 1 } END { exit !found }' "$PASSWD_FILE"
}

has_group() {
  awk -F: -v id="$1" '$3 == id { found = 1 } END { exit !found }' "$GROUP_FILE"
}

name_taken() {
  awk -F: -v name="$2" '$1 == name { found = 1 } END { exit !found }' "$1"
}

# Prints $2 when no entry in file $1 uses it as a name, otherwise $2-$3.
free_name() {
  if name_taken "$1" "$2"; then
    printf '%s-%s' "$2" "$3"
  else
    printf '%s' "$2"
  fi
}

ensure_writable_home() {
  if [ -n "${HOME:-}" ] && [ "$HOME" != "/" ]; then
    mkdir -p "$HOME" 2>/dev/null || true
  fi

  if [ -n "${HOME:-}" ] && [ "$HOME" != "/" ] && [ -w "$HOME" ]; then
    return
  fi

  HOME="/tmp/devhangar-home-$current_uid"
  mkdir -p -m 700 "$HOME"
  export HOME
}

add_group_entry() {
  if has_group "$current_gid"; then
    return
  fi

  if [ ! -w "$GROUP_FILE" ]; then
    echo "entrypoint: $GROUP_FILE is not writable, skipping the group entry for gid $current_gid" >&2
    return
  fi

  group_name="$(free_name "$GROUP_FILE" "$GROUP_BASE_NAME" "$current_gid")"
  echo "$group_name:x:$current_gid:" >>"$GROUP_FILE"
}

add_user_entry() {
  if has_user "$current_uid"; then
    return
  fi

  if [ ! -w "$PASSWD_FILE" ]; then
    echo "entrypoint: $PASSWD_FILE is not writable, skipping the user entry for uid $current_uid" >&2
    return
  fi

  user_name="$(free_name "$PASSWD_FILE" devhangar "$current_uid")"
  home_directory="${HOME:-/}"
  echo "$user_name:x:$current_uid:$current_gid:DevHangar:$home_directory:/bin/bash" >>"$PASSWD_FILE"
}

# Prints the group id that owns the Docker socket, or nothing when there is no socket.
docker_socket_gid() {
  if [ -S "$DOCKER_SOCKET" ]; then
    stat -c %g "$DOCKER_SOCKET"
  fi
}

# Prints "uid:gid" of a path, or nothing when it does not exist.
owner_of() {
  if [ -e "$1" ]; then
    stat -c %u:%g "$1"
  fi
}

# When the data directory is mounted at a different path than it has on the host (DEVHANGAR_HOST_DATA_DIR), the
# Docker daemon would look for the wrong folder when DevHangar asks it to bind-mount a workspace. So make the host's
# path exist in here too, as a link to the real mount, and run DevHangar with that path as its data directory.
# Every path DevHangar hands to Docker and the devcontainer CLI is then the same on both sides.
link_host_data_directory() {
  if [ -z "${DEVHANGAR_HOST_DATA_DIR:-}" ] || [ "$DEVHANGAR_HOST_DATA_DIR" = "${DEVHANGAR_DATA_DIR:-}" ]; then
    return
  fi

  case "$DEVHANGAR_HOST_DATA_DIR" in
    /*) ;;
    *)
      echo "entrypoint: DEVHANGAR_HOST_DATA_DIR must be an absolute path, got '$DEVHANGAR_HOST_DATA_DIR'" >&2
      exit 1
      ;;
  esac

  if [ -z "${DEVHANGAR_DATA_DIR:-}" ]; then
    echo "entrypoint: DEVHANGAR_HOST_DATA_DIR needs DEVHANGAR_DATA_DIR, the path of the mount in this container" >&2
    exit 1
  fi

  if [ -e "$DEVHANGAR_HOST_DATA_DIR" ] && [ ! -L "$DEVHANGAR_HOST_DATA_DIR" ]; then
    echo "entrypoint: $DEVHANGAR_HOST_DATA_DIR already exists in the container and is not a link, so it cannot stand in for the data directory" >&2
    exit 1
  fi

  mkdir -p "$(dirname "$DEVHANGAR_HOST_DATA_DIR")"
  ln -sfn "$DEVHANGAR_DATA_DIR" "$DEVHANGAR_HOST_DATA_DIR"

  echo "entrypoint: $DEVHANGAR_HOST_DATA_DIR is linked to $DEVHANGAR_DATA_DIR; using it as the data directory"

  mounted_data_dir="$DEVHANGAR_DATA_DIR"
  DEVHANGAR_DATA_DIR="$DEVHANGAR_HOST_DATA_DIR"
  export DEVHANGAR_DATA_DIR
}

# The home defaults to a directory inside the data directory, so docker logins and tool config survive
# the container being recreated.
resolve_root_home() {
  if [ -n "${DEVHANGAR_HOME:-}" ]; then
    HOME="$DEVHANGAR_HOME"
  elif [ -n "${DEVHANGAR_DATA_DIR:-}" ]; then
    HOME="$DEVHANGAR_DATA_DIR/home"
  else
    HOME="/tmp/devhangar-home-$run_uid"
  fi

  export HOME
}

# A full recursive chown walks every cloned file, so it only happens when the top of the data directory has
# the wrong owner (first start, or PUID/PGID changed). Otherwise only the data directory and the home are checked.
prepare_data_directory() {
  if [ -z "${DEVHANGAR_DATA_DIR:-}" ]; then
    return
  fi

  real_directory="${mounted_data_dir:-$DEVHANGAR_DATA_DIR}"

  mkdir -p "$real_directory" "$HOME"

  wanted="$run_uid:$run_gid"

  if [ "$(owner_of "$real_directory")" != "$wanted" ]; then
    echo "entrypoint: giving $real_directory to $wanted"
    chown -R -h "$wanted" "$real_directory"
  fi

  if [ "$(owner_of "$HOME")" != "$wanted" ]; then
    chown -R -h "$wanted" "$HOME"
  fi
}

# The user needs its own group plus the one that owns the Docker socket. Group 0 is only used when the socket
# really belongs to it; the socket is the thing that has to be reachable.
supplementary_groups() {
  socket_gid="$(docker_socket_gid)"

  if [ -z "$socket_gid" ]; then
    echo "entrypoint: no Docker socket at $DOCKER_SOCKET, so workspaces cannot be managed" >&2
    echo "$run_gid"
    return
  fi

  if [ "$socket_gid" = "$run_gid" ]; then
    echo "$run_gid"
    return
  fi

  echo "$run_gid,$socket_gid"
}

run_as_root() {
  run_uid="${PUID:-1000}"
  run_gid="${PGID:-1000}"

  if ! is_number "$run_uid" || ! is_number "$run_gid"; then
    echo "entrypoint: PUID and PGID must be numbers, got '$run_uid' and '$run_gid'" >&2
    exit 1
  fi

  link_host_data_directory
  resolve_root_home
  current_uid="$run_uid"
  current_gid="$run_gid"
  GROUP_BASE_NAME=devhangar

  add_group_entry
  add_user_entry
  prepare_data_directory

  groups="$(supplementary_groups)"

  exec setpriv --reuid="$run_uid" --regid="$run_gid" --groups="$groups" -- "$@"
}

is_number() {
  case "$1" in
    '' | *[!0-9]*) return 1 ;;
    *) return 0 ;;
  esac
}

if [ "$current_uid" = "0" ]; then
  run_as_root "$@"
fi

if [ -n "${DEVHANGAR_HOST_DATA_DIR:-}" ]; then
  echo "entrypoint: DEVHANGAR_HOST_DATA_DIR is ignored because the container was not started as root. Start it as root with PUID/PGID, or mount the data directory at the same path as on the host." >&2
fi

ensure_writable_home
add_group_entry
add_user_entry

exec "$@"
