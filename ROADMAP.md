# Roadmap: R2 for Windows 11

🇬🇧 English · [🇫🇷 Français](ROADMAP.fr.md)

**Goal:** a stable Windows 11 application in which R2 manages your files. Plan: [docs/PLAN-windows-app.md](docs/PLAN-windows-app.md).

**Constraints:** model file under 10 GB, local first, calm behaviour.

<img src="docs/assets/divider.svg" alt="" width="100%">

## Done

- [x] C# / .NET 10 rewrite: model connection, file engine with journal and undo, permissions, first-run screen
- [x] Local speech-to-text, click to talk and click to send
- [x] Reliability: no action announced that was not done; bench with real sentences
- [x] Planned parallel folder copies
- [x] Interface redesign: conversation, header and footer, menu drawer, windows inside the app, movable cards, mood outline
- [x] Spotify control through the Windows media controls, mini player, outline following the music

<img src="docs/assets/divider.svg" alt="" width="100%">

## Next

- [ ] Mood: R2 seems to stay on "curieux"
- [ ] File explorer: review search, preview and work with R2; try on a USB stick and a network drive
- [ ] Make visible what is coded: daily report, folder watch, ZIP backup, explorer selection sent to the model, learned habits
- [ ] Everyday speech: context, loose names, the user’s own words
- [ ] Tools loaded by context, with a sentence bench per group

<img src="docs/assets/divider.svg" alt="" width="100%">

## Later

- [ ] Open programs, run commands, terminal (one permission each, unticked by default)
- [ ] Read-only mail
- [ ] Controlled GitHub access
- [ ] Automations and memory
- [ ] R2’s reactions to Windows events
- [ ] Installer tried on a clean PC
- [ ] Web use in the browser

---

Branches: `feat/*` → `dev/integration` → `main`.
