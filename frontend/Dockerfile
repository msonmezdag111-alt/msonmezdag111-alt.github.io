# Fase 1: React-productiebuild met Vite
FROM node:22-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . ./
RUN npm run build

# Fase 2: nginx serveert de gebouwde bestanden uit dist/ en stuurt /api door naar de backend
FROM nginx:stable-alpine
# Bestanden in /etc/nginx/templates haalt de nginx-image bij het starten door envsubst,
# zodat ${BACKEND_URL} lokaal en op Azure een andere waarde kan hebben.
COPY nginx/default.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /app/dist /usr/share/nginx/html

ENV BACKEND_URL=http://api:8080
EXPOSE 80
