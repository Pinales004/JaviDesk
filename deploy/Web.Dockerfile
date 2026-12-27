FROM node:24-bookworm-slim AS build
WORKDIR /src
COPY package*.json ./
RUN npm ci --no-audit --no-fund
COPY angular.json tsconfig.json ./
COPY src/ ./src/
RUN npm run build -- --configuration lan

FROM caddy:2
COPY --from=build /src/dist/javidesk-web/browser /srv
