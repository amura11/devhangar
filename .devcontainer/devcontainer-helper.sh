#!/usr/bin/env bash
# Standard devcontainer lifecycle script. Keep this file identical in every project and
# refresh it with `bash .devcontainer/devcontainer-helper.sh update`; put project setup in the hooks.
#
#   create   postCreateCommand: default setup, then .devcontainer/post-create.sh if present
#   start    postStartCommand:  default setup, then .devcontainer/post-start.sh if present
#   update   replace this script with the latest copy from DEVCONTAINER_HELPER_UPDATE_URL
#
# Hooks are optional and run with bash, so they don't need to be executable. Any extra
# arguments after the command are passed on to the hook.
set -euo pipefail

# Raw URL of the published devcontainer-helper.sh. The DEVCONTAINER_HELPER_UPDATE_URL environment variable overrides it.
DEFAULT_UPDATE_URL="https://slagheap.hexcodesoftware.com/ItsAMeAndrewQ/devcontainer-template/raw/branch/main/.devcontainer/devcontainer-helper.sh"

SCRIPT_PATH="$(realpath "${BASH_SOURCE[0]}")"
SCRIPT_DIR="$(dirname "$SCRIPT_PATH")"

CLAUDE_DIR="${CLAUDE_CONFIG_DIR:-$HOME/.claude}"
GH_DIR="$HOME/.config/gh"

usage() {
  echo "Usage: $(basename "$SCRIPT_PATH") <create|start|update> [hook args...]"
}

# Claude Code and gh keep their logins in two named volumes that every devcontainer on this
# Docker host mounts (see "mounts" in devcontainer.json): log in once anywhere and the rest
# see it. Docker creates a new volume's root owned by root, so hand it to this user. Only
# the root: everything below it is ours, and the Claude volume holds every project's history.
fix_shared_volumes() {
  local dir
  for dir in "$CLAUDE_DIR" "$GH_DIR"; do
    if [ -d "$dir" ] && [ ! -O "$dir" ]; then
      sudo chown "$(id -u):$(id -g)" "$dir"
    fi
  done
}

report_logins() {
  if command -v claude >/dev/null && [ ! -f "$CLAUDE_DIR/.credentials.json" ]; then
    echo "Claude Code: not logged in. Run 'claude' once; every container on this host shares the login."
  fi

  if command -v gh >/dev/null && ! gh auth status >/dev/null 2>&1; then
    echo "GitHub CLI: not logged in. Run 'gh auth login' once; every container on this host shares the login."
  fi
}

run_hook() {
  local hook="$SCRIPT_DIR/$1"
  shift

  if [ -f "$hook" ]; then
    echo "==> $(basename "$hook")"
    bash "$hook" "$@"
  fi
}

cmd_create() {
  fix_shared_volumes
  run_hook post-create.sh "$@"
}

cmd_start() {
  fix_shared_volumes
  report_logins
  run_hook post-start.sh "$@"
}

download() {
  if command -v curl >/dev/null; then
    curl -fsSL "$1" -o "$2"
  elif command -v wget >/dev/null; then
    wget -q "$1" -O "$2"
  else
    echo "update: needs curl or wget" >&2
    return 1
  fi
}

cmd_update() {
  local url="${DEVCONTAINER_HELPER_UPDATE_URL:-$DEFAULT_UPDATE_URL}"
  if [ -z "$url" ]; then
    echo "update: no URL. Set DEFAULT_UPDATE_URL in this script or DEVCONTAINER_HELPER_UPDATE_URL in the environment." >&2
    exit 1
  fi

  # Download next to the script so the final mv is an atomic rename on the same filesystem.
  # Global, not local: the EXIT trap runs after this function has returned.
  UPDATE_TMP="$(mktemp "$SCRIPT_DIR/.devcontainer-helper.sh.XXXXXX")"
  trap 'rm -f "$UPDATE_TMP"' EXIT
  local tmp="$UPDATE_TMP"

  download "$url" "$tmp"

  # Refuse anything that isn't this script, such as an HTML login or error page.
  if ! head -n 1 "$tmp" | grep -q '^#!.*bash' || ! grep -q 'cmd_update()' "$tmp" || ! bash -n "$tmp"; then
    echo "update: $url did not return a valid devcontainer-helper.sh; nothing changed." >&2
    exit 1
  fi

  if cmp -s "$tmp" "$SCRIPT_PATH"; then
    echo "devcontainer-helper.sh is already up to date."
    return
  fi

  chmod --reference="$SCRIPT_PATH" "$tmp" 2>/dev/null || chmod 755 "$tmp"
  mv "$tmp" "$SCRIPT_PATH"
  trap - EXIT
  echo "devcontainer-helper.sh updated from $url. Review it with: git diff -- $SCRIPT_PATH"
}

command="${1:-}"
if [ $# -gt 0 ]; then
  shift
fi

case "$command" in
  create) cmd_create "$@" ;;
  start) cmd_start "$@" ;;
  update) cmd_update "$@" ;;
  -h|--help|help) usage ;;
  *) usage >&2; exit 2 ;;
esac
