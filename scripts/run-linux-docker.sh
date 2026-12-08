#!/usr/bin/env bash
# Wrapper so you do not run compose from scripts/ by mistake.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
LINUX="$ROOT/scripts/linux"
if [[ ! -f "$LINUX/saigonbite.env.example" ]]; then
  echo "Missing $LINUX — run: cd $ROOT && git pull"
  exit 1
fi
cd "$LINUX"
if [[ ! -f saigonbite.env ]]; then
  cp saigonbite.env.example saigonbite.env
  echo "Created scripts/linux/saigonbite.env — edit it, then run this script again."
  exit 0
fi
ARCH="$(uname -m)"
FILE=docker-compose.yml
if [[ "$ARCH" == "aarch64" || "$ARCH" == "arm64" ]]; then
  FILE=docker-compose.arm.yml
  echo "ARM64 host → using $FILE"
fi
exec docker compose -f "$FILE" up -d --build "$@"