# DevHangar production image (multi-stage).
# Build from the repo root:  docker build -f docker/Dockerfile -t devhangar .

# --- Frontend ---------------------------------------------------------------
FROM node:24-slim AS web
WORKDIR /web
COPY web/package*.json ./
RUN npm ci
COPY web/ ./
RUN npm run build

# --- Backend ----------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY Directory.Build.props .editorconfig DevHangar.slnx ./
COPY src/ src/
RUN dotnet publish src/DevHangar.Api -c Release -o /out
COPY --from=web /web/build /out/wwwroot

# --- Runtime ----------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0
ARG VERSION=dev
ARG SOURCE_URL=
LABEL org.opencontainers.image.title="DevHangar" \
      org.opencontainers.image.description="Self-hosted manager for devcontainer workspaces" \
      org.opencontainers.image.source="${SOURCE_URL}" \
      org.opencontainers.image.version="${VERSION}"

RUN apt-get update \
 && apt-get install -y --no-install-recommends git openssh-client openssh-server ca-certificates curl \
 && rm -rf /var/lib/apt/lists/* \
 && mkdir -p /run/sshd

# Docker CLI + buildx (talks to the host daemon via the mounted socket)
COPY --from=docker:cli /usr/local/bin/docker /usr/local/bin/docker
COPY --from=docker/buildx-bin /buildx /usr/libexec/docker/cli-plugins/docker-buildx

# Node + devcontainer CLI
COPY --from=node:24-slim /usr/local/bin/node /usr/local/bin/node
COPY --from=node:24-slim /usr/local/lib/node_modules /usr/local/lib/node_modules
RUN ln -s ../lib/node_modules/npm/bin/npm-cli.js /usr/local/bin/npm \
 && npm install -g @devcontainers/cli \
 && ln -sf ../lib/node_modules/@devcontainers/cli/devcontainer.js /usr/local/bin/devcontainer

WORKDIR /app
COPY --from=api /out ./

# The container runs as an arbitrary uid:gid from compose. The entrypoint adds passwd/group entries for it,
# so /etc/passwd and /etc/group must be writable by that uid, which is not known at build time.
RUN chmod 666 /etc/passwd /etc/group
COPY --chmod=755 docker/entrypoint.sh /usr/local/bin/devhangar-entrypoint
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DEVHANGAR_VERSION=${VERSION}
# 2222 is the built-in SSH server for VS Code (DEVHANGAR_SSH_PORT; 0 turns it off).
EXPOSE 8080 2222

# The updater waits for this before it deletes the previous container, and rolls back if it never passes.
HEALTHCHECK --interval=10s --timeout=5s --start-period=30s --retries=3 \
  CMD curl -fsS http://localhost:8080/api/health || exit 1

ENTRYPOINT ["devhangar-entrypoint"]
CMD ["dotnet", "DevHangar.Api.dll"]
