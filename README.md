# Nano Watch companion

Windows tray app that puts an animated border on the displays you choose while Nano watches the screen locally (default: no Pi / HTTP).

## What you need

- Windows 10 or 11
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) to run a published build  
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) only if you build from source

## Quick start (published app)

From the repo root in **Git Bash**:

```bash
bash scripts/publish.sh
bash scripts/create-desktop-shortcut.sh
```

Double-click **Nano Watch** on the desktop, or run:

```bash
bash scripts/start.sh
```

`start.sh` publishes first if `publish/NanoWatch.exe` is missing.

## Daily use

1. Launch the app (shortcut or `start.sh`). Icon appears in the system tray.
2. If prompted, select one or more monitors → **Start watching**.
3. Each chosen display gets a teal animated border and a top-center label: **Nano is watching**.
4. **Stop** — use the small control at the bottom-left of the watched display (confirm to stop), or tray → **Stop watching**.
5. Tray menu: pause/resume, change monitors, **Nano settings…**, **Watch rules…**, debug log, exit.

Settings live under `%APPDATA%\NanoWatch\config.json`. Watch rules are edited in the UI (saved to `rules.json`).

**Local-only mode** is on by default (no calls to Nano Core). Turn it off in **Nano settings…** when the Pi API is ready.

### Watch rules (settings)

Open **Nano settings… → Watch rules…** or tray **Watch rules…**.

1. Pick a template under **Add** (e.g. **Outlook — unread appeared**).
2. Choose the **monitor** where that app is shown.
3. Adjust type-specific fields:
   - **Outlook — unread appeared** — OCR on the center of Outlook with the **Unread / Lukematon** filter. While “Ei lukemattomia viestejä” is visible the rule is armed; it alerts when that text disappears (new mail in the list).
   - **Website text in bar** — OCR on the top strip; set **text to match** (e.g. `is.fi` or `a.com|b.com`).
   - **Window title** — focused window title must contain your text (e.g. `Outlook`).
   - **Screen region change** — any large visual change in the capture region.
4. Set cooldown and toasts, then **Save**.
5. Optional: enable **Email me when this rule matches** and set **Email to** (or a default in Nano settings).

### Match email (Gmail)

1. Create a [Google App Password](https://myaccount.google.com/apppasswords) for Mail.
2. **Nano settings…** → **Match email (Gmail)**: SMTP host `smtp.gmail.com`, your Gmail address, app password, and **default notify address**.
3. **Save**, then **Test email** to confirm delivery.
4. In **Watch rules…**, check **Email me when this rule matches** on a rule (per-rule **Email to** overrides the default).

On match, Nano sends a short message (subject = alert text). Enable **Send thumbnail image on match** in Nano settings to attach a capture PNG.

Advanced: **Edit rules.json** in the rules window.

## Build from source

```bash
dotnet build NanoWatch.sln -c Release
dotnet run --project src/NanoWatch.App/NanoWatch.App.csproj -c Release
```

Use forward slashes in paths in Git Bash.

Before rebuilding or `dotnet run` again, exit from the tray (**Exit**). A running instance locks DLLs and the build can fail.

## Config path (Git Bash)

```bash
cd /c/Users/you/Desktop/Projects/nano-watch-companion
```

Replace with your actual clone path.