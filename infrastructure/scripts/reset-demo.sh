#!/usr/bin/env bash
set -euo pipefail

echo "[$(date -Iseconds)] reset started"

SCRIPT_DIR=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
REPO_ROOT=$(cd -- "$SCRIPT_DIR/../.." && pwd)

cd "$REPO_ROOT"

docker compose --env-file .env.hetzner -f infrastructure/compose/docker-compose.hetzner.yml down -v
docker compose --env-file .env.hetzner -f infrastructure/compose/docker-compose.hetzner.yml up --build -d

echo "[$(date -Iseconds)] reset finished"
