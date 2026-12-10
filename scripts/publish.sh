#!/usr/bin/env bash
# Publish only. For stop + publish + start, use restart.sh
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

if command -v taskkill.exe >/dev/null 2>&1; then
  taskkill.exe //IM NanoWatch.exe //F >/dev/null 2>&1 || true
  sleep 1
fi

dotnet publish src/NanoWatch.App/NanoWatch.App.csproj \
  -c Release -r win-x64 --self-contained false -o publish

echo "Published: $ROOT/publish/NanoWatch.exe"