#!/usr/bin/env bash
set -euo pipefail

echo "[$(date -Iseconds)] reset started"

cd /opt/sales-platform

docker compose --env-file .env.hetzner -f docker-compose.hetzner.yml down -v
docker compose --env-file .env.hetzner -f docker-compose.hetzner.yml up --build -d

echo "[$(date -Iseconds)] reset finished"
