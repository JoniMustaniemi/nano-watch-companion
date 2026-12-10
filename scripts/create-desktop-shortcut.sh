#!/usr/bin/env bash
# Desktop shortcut (uses PowerShell once — Windows .lnk files).
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PS1="$ROOT/scripts/Create-DesktopShortcut.ps1"
WIN_PS1="$(cygpath -w "$PS1")"

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$WIN_PS1"