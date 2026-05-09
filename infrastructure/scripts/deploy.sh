#!/usr/bin/env bash
set -euo pipefail

echo "[$(date -Iseconds)] deploy started"

SCRIPT_DIR=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
REPO_ROOT=$(cd -- "$SCRIPT_DIR/../.." && pwd)

cd "$REPO_ROOT"

git fetch origin
git checkout main
git pull --ff-only origin main

docker compose --env-file .env.hetzner -f infrastructure/compose/docker-compose.hetzner.yml up -d --build

curl -fsS http://127.0.0.1:5000/health >/dev/null
curl -fsS http://127.0.0.1:5173/health >/dev/null

echo "[$(date -Iseconds)] deploy finished"
