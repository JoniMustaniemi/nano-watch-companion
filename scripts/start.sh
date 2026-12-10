#!/usr/bin/env bash
# Launch Nano Watch from Git Bash (Windows).
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
EXE="$ROOT/publish/NanoWatch.exe"

if [[ ! -f "$EXE" ]]; then
  echo "Publishing to publish/ ..."
  (cd "$ROOT" && dotnet publish src/NanoWatch.App/NanoWatch.App.csproj \
    -c Release -r win-x64 --self-contained false -o publish)
fi

# start detach so the shell returns (tray app)
cmd.exe //c start "" "$(cygpath -w "$EXE")"