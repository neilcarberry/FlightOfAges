# Sky Ages - browser build served by nginx.
# Build context is the project root (see ../.dockerignore): only Builds/WebGL and Docker/ are sent.
#   docker build -f Docker/Dockerfile -t skyages-web .
#   docker run --rm -p 8080:8080 skyages-web      ->  http://localhost:8080
FROM nginxinc/nginx-unprivileged:1.27-alpine

LABEL org.opencontainers.image.title="Sky Ages" \
      org.opencontainers.image.description="Sky Ages (Unity WebGL) served by nginx"

COPY Docker/nginx.conf /etc/nginx/conf.d/default.conf
COPY --chown=nginx:nginx Builds/WebGL/ /usr/share/nginx/html/

EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
  CMD wget -q --spider http://127.0.0.1:8080/healthz || exit 1