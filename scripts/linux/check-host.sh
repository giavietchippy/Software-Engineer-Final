#!/usr/bin/env bash
# Run on the server to see why SQL Server Docker may fail.
set -euo pipefail
ARCH="$(uname -m)"
echo "Machine architecture: $ARCH"
echo "Docker: $(docker version --format '{{.Server.Os}}/{{.Server.Arch}}' 2>/dev/null || echo 'not running')"

case "$ARCH" in
  x86_64|amd64)
    echo ""
    echo "Use: docker compose -f scripts/linux/docker-compose.yml up -d --build"
    ;;
  aarch64|arm64)
    echo ""
    echo "This CPU is ARM64. mssql/server will NOT run natively (exec format error)."
    echo "Options:"
    echo "  1) docker compose -f scripts/linux/docker-compose.arm.yml up -d --build"
    echo "     (Azure SQL Edge — good for demo / class)"
    echo "  2) docker compose -f scripts/linux/docker-compose.web-only.yml up -d --build"
    echo "     (point ConnectionStrings__SaigonBite at SQL on another x86_64 machine or Azure)"
    echo "  3) On amd64 VPS only: default docker-compose.yml with platform: linux/amd64"
    ;;
  *)
    echo "Unknown arch — try web-only compose + remote SQL Server."
    ;;
esac