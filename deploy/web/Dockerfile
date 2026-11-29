# Build context: the repository root (see .dockerignore).
# Stages: build (React production build) -> web (Caddy with the build and the Caddyfile).

FROM node:22 AS build
WORKDIR /src/frontend

COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci

# VITE_API_URL is not set: the frontend calls the API on the same origin (/api).
COPY frontend/ ./
RUN npm run build


FROM caddy:2 AS web
COPY deploy/web/Caddyfile /etc/caddy/Caddyfile
COPY --from=build /src/frontend/dist /srv
