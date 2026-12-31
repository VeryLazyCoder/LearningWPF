FROM postgres:16-alpine

LABEL org.opencontainers.image.title="Brodilka PostgreSQL" \
      org.opencontainers.image.description="PostgreSQL 16 database image with pre-initialized Brodilka schema"

ENV POSTGRES_DB=brodilka \
    POSTGRES_USER=brodilka \
    POSTGRES_INITDB_ARGS="--encoding=UTF-8"

# Pre-create tables and indexes matching LearningWPF.Data.GameDbContext
COPY init/01-init.sql /docker-entrypoint-initdb.d/01-init.sql

EXPOSE 5432

HEALTHCHECK --interval=10s --timeout=5s --start-period=10s --retries=5 \
  CMD pg_isready -U "${POSTGRES_USER:-brodilka}" -d "${POSTGRES_DB:-brodilka}" || exit 1
