# ---------- Stage 1: build the Angular app ----------
FROM node:22-alpine AS build
WORKDIR /app

# Copy only the manifests first so the `npm ci` layer is cached until dependencies change.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npx ng build --configuration production

# ---------- Stage 2: serve the static files with nginx ----------
FROM nginx:alpine
# Files in /etc/nginx/templates get environment variables substituted at startup,
# so the backend address can change per environment without rebuilding the image.
COPY nginx.conf /etc/nginx/templates/default.conf.template
ENV API_URL=http://api:8080
# The @angular/build:application builder writes the browser bundle to dist/<project>/browser.
COPY --from=build /app/dist/outletiq-web/browser /usr/share/nginx/html

EXPOSE 80
HEALTHCHECK --interval=30s --timeout=3s CMD wget -qO- http://127.0.0.1/ >/dev/null || exit 1
