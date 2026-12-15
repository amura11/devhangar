#!/usr/bin/env bash
# Checks docker/entrypoint.sh against a real base image (needs Docker).
#
#   docker/test-entrypoint.sh [image]     default: mcr.microsoft.com/dotnet/aspnet:10.0
set -euo pipefail

IMAGE="${1:-mcr.microsoft.com/dotnet/aspnet:10.0}"
SCRIPT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/entrypoint.sh"
VOLUME="devhangar-entrypoint-test-$$"
FAILURES=0

docker volume create "$VOLUME" >/dev/null
trap 'docker volume rm -f "$VOLUME" >/dev/null' EXIT

# Runs the entrypoint in a throwaway container. Arguments are docker options, then the image and a command.
run_entrypoint() {
  docker run --rm --entrypoint /usr/local/bin/entrypoint -v "$SCRIPT:/usr/local/bin/entrypoint:ro" "$@"
}

expect_contains() {
  local name="$1" output="$2" expected="$3"

  if [[ "$output" == *"$expected"* ]]; then
    echo "ok   $name"
  else
    echo "FAIL $name: expected to find '$expected' in:"
    echo "$output" | sed 's/^/       /'
    FAILURES=$((FAILURES + 1))
  fi
}

expect_missing() {
  local name="$1" output="$2" unexpected="$3"

  if [[ "$output" != *"$unexpected"* ]]; then
    echo "ok   $name"
  else
    echo "FAIL $name: did not expect '$unexpected' in:"
    echo "$output" | sed 's/^/       /'
    FAILURES=$((FAILURES + 1))
  fi
}

socket_args=()
socket_gid=""
if [[ -S /var/run/docker.sock ]]; then
  socket_args=(-v /var/run/docker.sock:/var/run/docker.sock)
  socket_gid="$(stat -c %g /var/run/docker.sock)"
fi

root_args=(-e PUID=99 -e PGID=100 -e DEVHANGAR_DATA_DIR=/srv/dh -v "$VOLUME:/srv/dh")

output="$(run_entrypoint "${root_args[@]}" "$IMAGE" sh -c 'id -u; id -g; echo "HOME=$HOME"; stat -c "%u:%g" /srv/dh /srv/dh/home' 2>&1)"
expect_contains "root start runs as PUID" "$output" "99"
expect_contains "root start uses PGID" "$output" "100"
expect_contains "home defaults inside the data directory" "$output" "HOME=/srv/dh/home"
expect_contains "data directory is handed to PUID:PGID" "$output" "99:100"

output="$(run_entrypoint "${root_args[@]}" "$IMAGE" sh -c 'touch /srv/dh/created && stat -c "%u:%g" /srv/dh/created' 2>&1)"
expect_contains "files are created as PUID:PGID" "$output" "99:100"

output="$(run_entrypoint "${root_args[@]}" "$IMAGE" true 2>&1)"
expect_missing "a second start does not chown again" "$output" "giving /srv/dh"

if [[ -n "$socket_gid" ]]; then
  output="$(run_entrypoint "${root_args[@]}" "${socket_args[@]}" "$IMAGE" id -G 2>&1)"
  expect_contains "the Docker socket's group is added" "$output" "$socket_gid"
fi

link_args=(-e PUID=99 -e PGID=100 -e DEVHANGAR_DATA_DIR=/srv/dh -e DEVHANGAR_HOST_DATA_DIR=/mnt/host/dh -v "$VOLUME:/srv/dh")

output="$(run_entrypoint "${link_args[@]}" "$IMAGE" sh -c 'echo "DATA=$DEVHANGAR_DATA_DIR"; echo "HOME=$HOME"; readlink /mnt/host/dh; touch /mnt/host/dh/via-link && stat -c "%u:%g" /srv/dh/via-link' 2>&1)"
expect_contains "the host path becomes the data directory" "$output" "DATA=/mnt/host/dh"
expect_contains "the home follows the host path" "$output" "HOME=/mnt/host/dh/home"
expect_contains "the host path is a link to the mount" "$output" "/srv/dh"
expect_contains "files written through the link land in the mount as PUID:PGID" "$output" "99:100"

output="$(run_entrypoint -e PUID=99 -e PGID=100 -e DEVHANGAR_DATA_DIR=/srv/dh -e DEVHANGAR_HOST_DATA_DIR=relative/path "$IMAGE" true 2>&1 || true)"
expect_contains "a relative host path is rejected" "$output" "must be an absolute path"

output="$(run_entrypoint -e PUID=99 -e PGID=100 -e DEVHANGAR_HOST_DATA_DIR=/mnt/host/dh "$IMAGE" true 2>&1 || true)"
expect_contains "a host path without a data directory is rejected" "$output" "needs DEVHANGAR_DATA_DIR"

output="$(run_entrypoint --user 1234:5678 -e DEVHANGAR_DATA_DIR=/tmp -e DEVHANGAR_HOST_DATA_DIR=/mnt/host/dh "$IMAGE" true 2>&1 || true)"
expect_contains "a given user is told the host path is ignored" "$output" "DEVHANGAR_HOST_DATA_DIR is ignored"

output="$(run_entrypoint -e PUID=abc "$IMAGE" true 2>&1 || true)"
expect_contains "a non-numeric PUID is rejected" "$output" "must be numbers"

output="$(run_entrypoint --user 1234:5678 -e HOME=/ "$IMAGE" sh -c 'id -u; echo "HOME=$HOME"' 2>&1)"
expect_contains "a given user keeps its uid" "$output" "1234"
expect_contains "a given user gets a writable home" "$output" "HOME=/tmp/devhangar-home-1234"

if [[ "$FAILURES" -gt 0 ]]; then
  echo "$FAILURES check(s) failed"
  exit 1
fi

echo "All checks passed"
