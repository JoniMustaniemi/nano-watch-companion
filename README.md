# NanoWatch

**A calm, visible companion on your desktop while Nano keeps an eye on what matters.**

NanoWatch lives in the Windows system tray. You choose which displays to watch; each one gets a clear border so you always know monitoring is active. Behind that border, Nano runs the rules you define: watching the parts of the screen you care about and surfacing alerts when something changes.

You define what to watch once; Nano keeps watching while you work.

---

## What it does

- **Visible:** You always see which monitors are watched, from the border to the labels for active rules along the screen edge.
- **Rules:** Each watch is a named rule with its own region and condition. This is not a single blanket screen recording.
- **Local-first:** Matching stays on your machine until you turn off local-only mode and connect Nano Core.
- **Notify:** Per rule you can use tray notes, **Mail from Nano**, forwarding to Core, or a mix. Cooldowns keep alerts worth opening.

---

## Watching in practice

While a session is running, active rules show along the edge of the display. Name rules plainly (for example *Message watcher*, *New message in Discord*, or *Outlook - Mail*) so you can tell them apart at a glance. Select a label to briefly outline where that rule is looking.

To stop watching, use the tray menu or the stop control on the display. Both routes confirm first, so you do not end a session by mistake.

---

## The kinds of rules you can set

Templates give you a starting point; you assign a monitor, adjust the watched area if needed, and save. Every rule can also cool down between alerts so busy animations do not repeat the same ping.

### Outlook mail

For the Outlook **unread** view (app or browser). Nano looks at the empty-inbox message in the reading pane (“No unread messages” and equivalents). While that message is showing, nothing fires. When it goes away because mail landed in the list, that is a match.

### Screen region change

For a fixed rectangle on the display: a chat badge, a status light, a ticket count, a player slot. You draw the region or start from the default inside the Nano border. A match means that patch of screen changed in a real way, not every small flicker. Name the rule something you will recognize in the status strip and in email.

---

## When a rule matches

Each rule decides how it reaches you and how long to wait before it can fire again. Channels are independent: you can log locally only, email only, or combine them.

### On this PC

Optional tray notification, plus a debug log while you are setting regions and sensitivity.

### Email

Enable **Email me when this rule matches** on the rule (or set a default recipient in Nano settings). The subject is always **Mail from Nano**. The body is a few lines, signed by Nano.

- **Outlook mail:** a short note that new unread mail showed up in the view you are watching.
- **Screen region change:** *Pixels shifted. You asked to be told.* and a **Source:** line with the rule name you chose, such as *Message watcher* or *New message in Discord*.

You can attach a capture image from Nano settings when you want the email to include a screenshot of what triggered the rule.

### Nano Core

When local-only mode is off and the rule allows it, the match is published upstream for the rest of your Nano setup.

---

## Local by default

NanoWatch is built to work on your PC without calling the cloud. Watching the screen, reading text where a rule needs it, and sending tray or email alerts all happen locally until you choose otherwise.

Linking to Nano Core is deliberate: you add the connection in settings and turn off local-only when you want matches to flow into the wider Nano setup.

Your rules and preferences stay in your own Windows account. Only point Nano at parts of the screen you are allowed to monitor.

---

## Part of Nano

NanoWatch is the Windows desktop piece of the **Nano UI** and **Nano Core** project: the on-screen presence, local watching, and optional bridge when you connect to Core.