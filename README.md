# NanoWatch

**A calm, visible companion on your desktop while Nano keeps an eye on what matters.**

NanoWatch lives in the Windows system tray. You choose which displays to watch; each one gets a clear border so you always know monitoring is active. Behind that border, Nano runs the rules you define, watching parts of the screen and letting you know when something worth your attention happens.

No separate capture box to babysit. You stay at your keyboard and Nano does the staring.

---

## What it does

| | |
|---|---|
| **Shows you it’s on** | Animated border and status on the monitors you pick |
| **Watches with rules** | Mail, browser chrome, window focus, or “something changed here” |
| **Stays local by default** | Works fully on your PC until you connect it to Nano Core |
| **Reaches you your way** | Optional email when a rule fires, with a tone that’s short and human |

```mermaid
flowchart LR
  You[You at the desk] --> Displays[Chosen displays]
  Displays --> NanoWatch[NanoWatch]
  NanoWatch --> Rules[Your rules]
  Rules --> Alert[Toast or email]
  Rules --> Core[Nano Core optional]
```

---

## Watching in practice

When watching is on, you’ll see which rules are active along the edge of the screen. Names you give rules—*Message watcher*, *New message in Discord*, *Outlook — Mail*—are how you tell them apart at a glance. Tap a label to flash where that rule is looking on screen.

Stopping is deliberate: tray menu or the small stop control on the display, so you don’t kill monitoring by accident.

---

## The kinds of rules you can set

**Outlook — mail**  
Watches the familiar “no unread messages” empty state. When real mail shows up in that view, Nano treats it as a match. Built for the unread filter experience in Outlook on the web or app.

**Something on screen changed**  
Draw a region (or use a sensible default inside the border). When that area looks meaningfully different—new message badge, status flip, dashboard tile—you get notified. Name the rule so you know *what* changed when the alert arrives.

**Text in the top of the screen**  
Useful when a URL bar, tab strip, or header carries the signal you care about.

**Window title**  
Fires when the frontmost window on that display has a title that matches what you typed—handy for “only when Outlook is actually in front.”

Every rule can cool down between alerts so a lively animation doesn’t spam you.

---

## When a rule matches

Nano can whisper or shout—your choice.

- **On the PC** — optional tray notification and a detailed log while you’re tuning things.
- **By email** — turn on “email me when this rule matches” per rule. Messages come **from Nano**: a simple subject like **Mail from Nano**, a brief body, and for screen watches a **Source:** line with the rule name you chose (`Message watcher`, `New message in ODOO`, etc.). Outlook mail uses its own short line about new mail; region watches use *Pixels shifted. You asked to be told.*
- **To Nano Core** — when you’re past local-only mode and want events upstream for the rest of your Nano setup.

You decide per rule what fires and how often.

---

## Local-first

Out of the box, NanoWatch does not phone home. Screen checks, OCR, and alerts all run on your machine. Connecting to Nano Core is an explicit settings change—API address, key, and turning off local-only when you’re ready.

Your rules and preferences live in your Windows user profile (`NanoWatch` under AppData). Treat screen regions like any sensitive workflow: only watch what you’re allowed to watch.

---

## Why it exists

NanoWatch is the piece that makes “Nano is watching” literal on Windows: visible borders, named rules, and alerts that name *what* you cared about—not a wall of technical logs. It’s meant to run for hours, fade into the background, and speak up when your rules say so.

*Part of the Nano companion family.*
