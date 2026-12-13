# DevHangar production image (multi-stage). Draft for M1 — not yet built/tested.
# Build from the repo root:  docker build -f docker/Dockerfile -t devhangar .

# --- Frontend ---------------------------------------------------------------
FROM node:24-slim AS web
WORKDIR /web
COPY web/package*.json ./
RUN npm ci || npm install
COPY web/ ./
RUN npm run build

# --- Backend ----------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY . .
RUN dotnet publish src/DevHangar.Api -c Release -o /out
COPY --from=web /web/build /out/wwwroot

# --- Runtime ----------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN apt-get update \
 && apt-get install -y --no-install-recommends git openssh-client ca-certificates \
 && rm -rf /var/lib/apt/lists/*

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
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "DevHangar.Api.dll"]
