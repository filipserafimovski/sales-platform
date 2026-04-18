#!/usr/bin/env bash
set -euo pipefail

echo "[$(date -Iseconds)] deploy started"

cd /opt/sales-platform

git fetch origin
git checkout main
git pull --ff-only origin main

docker compose --env-file .env.hetzner -f docker-compose.hetzner.yml up -d --build

curl -fsS http://127.0.0.1:5000/health >/dev/null
curl -fsS http://127.0.0.1:5173/health >/dev/null

echo "[$(date -Iseconds)] deploy finished"
