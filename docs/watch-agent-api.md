# Watch agent API (handoff for nano-core)

**Status:** Spec only — companion posts events; nano-core implementation pending.

## Auth

Same as other `/api/*` routes: `Authorization: Bearer <API_KEY>` when `API_KEY` is set in nano-core `.env`.

## POST `/api/watch/events`

Companion reports a rule match.

```json
{
  "event_id": "uuid",
  "device_id": "stable-device-id",
  "rule_id": "local-rule-id",
  "rule_name": "CI status",
  "monitor_id": "hash",
  "type": "match",
  "summary": "Text matched: Build failed",
  "at": "2026-12-10T09:00:00Z",
  "thumbnail_base64": null
}
```

**Behavior**

- Idempotent on `event_id` (ignore duplicates within 24h).
- Append activity log: `kind: log`, `source: watch.agent`.
- Optional TTS of `summary` on the Pi (`WATCH_AGENT_TTS` env, default on).

Response: `204` or `200`.

## POST `/api/watch/heartbeat` (optional)

```json
{
  "device_id": "…",
  "device_name": "desk-pc",
  "version": "0.1.0",
  "monitors": [{ "id": "…", "name": "DISPLAY1", "watching": true }],
  "at": "ISO8601"
}
```

Response: `204`.

## GET `/api/health`

Used by the companion to show Pi connectivity in the tray (already exists).
