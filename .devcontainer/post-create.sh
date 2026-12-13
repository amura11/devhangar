#!/usr/bin/env bash
set -euo pipefail

echo "==> System packages"
sudo apt-get update -qq
sudo apt-get install -y -qq sqlite3 >/dev/null

echo "==> Data dir ($DEVHANGAR_DATA_DIR)"
sudo mkdir -p "$DEVHANGAR_DATA_DIR"
sudo chown "$(id -u):$(id -g)" "$DEVHANGAR_DATA_DIR"

echo "==> devcontainer CLI"
npm install -g @devcontainers/cli

echo "==> .NET restore"
dotnet restore DevHangar.slnx
if [ -f .config/dotnet-tools.json ]; then
  dotnet tool restore
fi

echo "==> Web dependencies"
cd web
if [ -f package-lock.json ]; then
  npm ci
else
  npm install
fi

if [ -z "${CLAUDE_CODE_OAUTH_TOKEN:-}" ]; then
  echo "CLAUDE_CODE_OAUTH_TOKEN not set on the host; run 'claude' to log in manually."
fi

echo "==> Done. Run 'dotnet run --project src/DevHangar.Api' and 'npm run dev --prefix web'."
