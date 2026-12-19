# Nano Watch

This repository is part of the **Nano** project:

| Project | What it is |
|---------|------------|
| [**Nano Core**](https://github.com/JoniMustaniemi/nano-core) | The assistant on your Raspberry Pi: chat, voice, timers, calendar, and the API other clients call. |
| [**Nano UI**](https://github.com/JoniMustaniemi/nano-ui) | The browser front end for Nano Core on the Pi. |
| [**Nano Watch**](https://github.com/JoniMustaniemi/nano-watch-companion) | **This repo.** Windows tray app: watch displays, run screen rules, optionally forward matches to Core. |
| [**Nano SailfishOS**](https://github.com/JoniMustaniemi/nano-sailfishOS) | Thin Android chat client for the Commodore Callback 8020 (text + quick commands, no browser). |

**A calm, visible companion on your desktop while Nano Watch keeps an eye on what matters.**

Nano Watch lives in the Windows system tray. You choose which displays to watch; each one gets a clear border so you always know monitoring is active. Behind that border, it runs the rules you define: a slice of a build dashboard, a terminal window, a video feed, or any region that should not change without you knowing.

You define what to watch once; Nano Watch keeps watching while you work.

---

## What it does

- **Visible:** You always see which monitors are watched, from the border to the labels for active rules along the screen edge.
- **Rules:** Each watch is a named rule with its own region and condition. This is not a single blanket screen recording.
- **Local by default:** Matching stays on your machine until you turn off local-only mode and connect Nano Core.
- **Notify:** Per rule you can use tray notes, **Mail from Nano**, **Ntfy** push notification, forwarding to Core, or a mix. Cooldowns keep alerts worth opening.

---

## Watching in practice

While a session is running, active rules show along the edge of the display. Give each rule a name that means something to you (for example *Main CI*, *Deploy terminal*, or *Yard camera feed*) so you can tell them apart at a glance. Select a label to briefly outline where that rule is looking.

To stop watching, use the tray menu or the stop control on the display.

---

## The kinds of rules you can set

Templates give you a starting point; you assign a monitor, adjust the watched area if needed, and save. Every rule can also cool down between alerts so busy animations do not repeat the same ping.

### Outlook mail

For the Outlook **unread** view (app or browser). Nano Watch looks at the empty-inbox message in the reading pane (“No unread messages” and equivalents). While that message is showing, nothing fires. When it goes away because mail landed in the list, that is a match.

### Screen region change

For a fixed rectangle on the display: a CI job finished or failed, fresh output in a deploy terminal, a new frame on a live video or OBS preview, a metric or chart that moved, a queue depth that ticked, or a full-screen view you want watched while your attention is somewhere else. You draw the region or start from the default inside the Nano Watch border. A match means that patch of screen changed in a meaningful way, not every small flicker. Name the rule something you will recognize in the status strip and in email.

---

## When a rule matches

Each rule decides how it reaches you and how long to wait before it can fire again. Channels are independent: you can log locally only, email only, or combine them.

### On this PC

Optional tray notification, plus a debug log while you are setting regions and sensitivity.

### Email

Enable **Email me when this rule matches** on the rule (or set a default recipient in **Nano Watch** settings). Alerts are sent as **Mail from Nano**: a short subject line, a few lines in the body, signed by Nano.

- **Outlook mail:** a short alert when that rule matches.
- **Screen region change:** a short alert when that rule matches, including which rule fired.

You can attach a capture image from **Nano Watch** settings when you want the email to include a screenshot of what triggered the rule.

### Ntfy (push notification)

Enable **Ntfy me when this rule matches** on the rule (or set a default topic in **Nano Watch** settings under **Match Ntfy**). Subscribe to your topic in the [Ntfy app](https://ntfy.sh); pick a name that is hard to guess, because on public servers the topic is the secret. Use **Test Ntfy** before you rely on a rule.

Works in local-only mode: Nano Watch sends only the alert text to your server (default `https://ntfy.sh`) over HTTPS. Topics live in your Windows account data under `%AppData%\NanoWatch\`, stored encrypted, not in this repo. [Read more about Ntfy](https://docs.ntfy.sh/).

### Nano Core

When local-only mode is off and the rule allows it, the match is published upstream for the rest of your Nano setup.

---

## Local by default

Nano Watch is built to work on your PC without calling the cloud. Watching the screen, reading text where a rule needs it, and sending tray or email alerts all happen locally until you choose otherwise.

Linking to Nano Core is deliberate: you add the connection in **Nano Watch** settings and turn off local-only when you want matches to flow into the wider Nano setup.

Your rules and preferences stay in your own Windows account. Only point Nano Watch at parts of the screen you are allowed to monitor.
