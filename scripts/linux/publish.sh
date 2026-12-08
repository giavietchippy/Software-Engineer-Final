#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="$ROOT/dist/linux/saigonbite"
RID="${RID:-linux-x64}"

echo "Publishing SaigonBite.Web → $OUT ($RID)"
dotnet publish "$ROOT/SaigonBite.Web/SaigonBite.Web.csproj" \
  -c Release \
  -r "$RID" \
  --self-contained false \
  -o "$OUT"

echo "Done. Copy $OUT to the server and use saigonbite.service + saigonbite.env.example"