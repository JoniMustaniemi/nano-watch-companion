#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

dotnet publish src/NanoWatch.App/NanoWatch.App.csproj \
  -c Release -r win-x64 --self-contained false -o publish

echo "Published: $ROOT/publish/NanoWatch.exe"