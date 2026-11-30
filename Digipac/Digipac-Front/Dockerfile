# syntax=docker/dockerfile:1.7
# Digipac Front (Angular 21) · build multi-stage servido por Nginx
# Contexto de build: Digipac/Digipac-Front (ver docker-compose.yml en la raíz del repositorio)

ARG NODE_VERSION=22
ARG NGINX_VERSION=1.27

# ---------------------------------------------------------------- 1. Build Angular
FROM node:${NODE_VERSION}-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN --mount=type=cache,id=digipac-npm,target=/root/.npm \
    npm ci --no-audit --no-fund

COPY . .

# environment.ts y environment.prod.ts no se versionan: se generan aquí.
# API_BASE_URL relativo (/api) => la API y SignalR (/hubs) se sirven por el mismo origen vía Nginx.
# GOOGLE_MAPS_BROWSER_KEY es la llave de NAVEGADOR (pública por diseño, restringida por referrer).
ARG APP_VERSION=1.0.1
ARG API_BASE_URL=/api
ARG SIGNALR_HUB_URL=/hubs/notifications
ARG GOOGLE_MAPS_BROWSER_KEY=""
RUN test -n "$SIGNALR_HUB_URL" || { echo "SIGNALR_HUB_URL no puede estar vacío" >&2; exit 1; } \
    && mkdir -p src/environments \
    && for target in environment.ts environment.prod.ts; do \
         printf "export const environment = {\n  appVersion: '%s',\n  production: true,\n  apiBaseUrl: '%s',\n  signalRHubUrl: '%s',\n  googleMapsApiKey: '%s',\n};\n" \
           "$APP_VERSION" "$API_BASE_URL" "$SIGNALR_HUB_URL" "$GOOGLE_MAPS_BROWSER_KEY" > "src/environments/$target"; \
       done \
    && npx ng build --configuration production

# ---------------------------------------------------------------- 2. Runtime Nginx
FROM nginx:${NGINX_VERSION}-alpine AS runtime

RUN rm -f /etc/nginx/conf.d/default.conf
COPY nginx.conf /etc/nginx/conf.d/digipac.conf
COPY --from=build /app/dist/Digipac-Front/browser /usr/share/nginx/html

EXPOSE 80
HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
    CMD wget -q --spider http://127.0.0.1/healthz || exit 1
