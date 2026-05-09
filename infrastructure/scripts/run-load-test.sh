#!/usr/bin/env bash

set -euo pipefail

LEADS_VUS=${1:-20}
NOCALL_VUS=${2:-10}
REPORT_VUS=${3:-10}
SCRIPT_DIR=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
REPO_ROOT=$(cd -- "$SCRIPT_DIR/../.." && pwd)

docker run --rm \
  --network host \
  -u "$(id -u):$(id -g)" \
  -e LEADS_VUS="$LEADS_VUS" \
  -e NOCALL_VUS="$NOCALL_VUS" \
  -e REPORT_VUS="$REPORT_VUS" \
  -v "$REPO_ROOT:/app" \
  grafana/k6 run /app/SalesPlatform/tests/load/loadtest.js
