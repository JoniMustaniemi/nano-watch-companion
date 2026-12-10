# Nano Watch (companion)

Windows companion for [Nano Core](https://github.com/JoniMustaniemi/nano-core). Run **NanoWatch.exe**, pick displays, and see an animated border on each watched monitor while Nano analyzes the screen locally.

## Prerequisites

- Windows 10/11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (build) — desktop runtime 8.x is enough to **run** a published exe

## Build and run

```powershell
cd C:\Users\musta\Desktop\Projects\nano-watch-companion
dotnet build NanoWatch.sln -c Release
dotnet run --project src\NanoWatch.App\NanoWatch.App.csproj -c Release
```

Published single-folder exe:

```powershell
dotnet publish src\NanoWatch.App\NanoWatch.App.csproj -c Release -r win-x64 --self-contained true -o publish
.\publish\NanoWatch.exe
```

## First test (local-only, no Nano)

Defaults are tuned for safe local testing:

- **Local-only mode** is on (`config.json`) — no HTTP to Nano Core.
- **Debug log** window shows session/engine/Nano summary and per-rule evaluation lines (`MATCH` vs `ok`).

```powershell
dotnet run --project src\NanoWatch.App\NanoWatch.App.csproj -c Release
```

1. Pick a monitor → **Start watching** — teal animated border on that display.
2. Watch the debug window: engine polls; lines like `ok · …: No significant change.` until you change visible content.
3. After a region change, expect `MATCH · …` and `>>> FIRED · …` (starter rule uses full-screen region change, ~20s cooldown).
4. Tray: **Pause / Resume**, **Show debug log**, **Nano settings…** to turn off local-only when the Pi API exists.

Config and rules: `%APPDATA%\NanoWatch\` (`config.json`, `rules.json`).

## Usage

1. Launch the app (tray icon).
2. Select one or more monitors → **Start watching**.
3. Animated teal border appears on each selected display; input passes through (click-through).
4. Tray: pause/resume, change monitors, exit.

## Repo layout

| Project | Role |
|---------|------|
| `NanoWatch.App` | Tray + monitor picker (executable) |
| `NanoWatch.Overlay` | Per-monitor animated border windows |
| `NanoWatch.Core` | Monitors, capture, storage, Nano HTTP client |
| `NanoWatch.Core.Tests` | Unit tests |

## Nano Core API

See [docs/watch-agent-api.md](docs/watch-agent-api.md) for Pi-side endpoints (not implemented in core yet).

## MVP status

- [x] Multi-monitor selection
- [x] Animated watching border (click-through)
- [x] Tray session pause/resume
- [x] Starter `rules.json` + tray “Edit rules…”
- [x] Region-change + OCR engine, cooldowns, local toast
- [x] Local-only mode + on-screen debug log (first tests without Pi)
- [x] POST events + offline queue replay (Nano API handoff; skipped when local-only)
- [ ] Windows OCR for `text_contains` rules (stub returns empty until WinRT OCR is wired)
- [ ] Rule editor UI + region picker (setup mode)
