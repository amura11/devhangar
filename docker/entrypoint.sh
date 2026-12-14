#!/bin/sh
# DevHangar runs as whatever "user: uid:gid" the compose file gives it, and that uid usually has no
# entry in the image's /etc/passwd. Tools that look up the current user then fail: the devcontainer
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

  group_name="$(free_name "$GROUP_FILE" docker "$current_gid")"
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
  echo "$user_name:x:$current_uid:$current_gid:DevHangar:$home_directory:/usr/sbin/nologin" >>"$PASSWD_FILE"
}

ensure_writable_home
add_group_entry
add_user_entry

exec "$@"
