# Roadmap — R2 for Windows 11

🇬🇧 English · [🇫🇷 Français](ROADMAP.fr.md)

**Goal:** a **stable Windows 11 application** where R2 manages your files. Plan: [docs/PLAN-windows-app.md](docs/PLAN-windows-app.md).

**Constraints:** model file under 10 GB · local first · R2 keeps his look, beeps and calm behaviour.

<img src="docs/assets/divider.svg" alt="" width="100%">

## Done — Rewrite in C# (.NET 10, WPF)

- [x] Steps 0 to 2 — Model trial (Ministral 3 14B), file engine with journal and undo, model tool calls ([app/](app/README.md))
- [x] Step 3 — Windows 11 window with R2's look, beeps and subtitles; PDF, DOCX and XLSX reading
- [x] Step 4 — Local speech-to-text: click to talk, click to send, with a live preview
- [x] Step 5 — Permissions and first-run screen
- [x] Interface — console panels, menu drawer with the settings, start-up animation

<img src="docs/assets/divider.svg" alt="" width="100%">

## Next, in this order

1. [ ] Reliability — R2 never announces an action that was not done (done, #139); bench with the owner's real sentences (#117)
2. [ ] Step 7a, 7b — File explorer: browse, then act ([plan](docs/PLAN-windows-app.md#step-7--the-file-explorer))
3. [ ] Step 7c, 7d — File explorer: search and preview, then work with R2
4. [ ] Everyday speech: context, loose names, the user's words
5. [ ] R2 and Windows: the bickering couple
6. [ ] More powers, one box each, unticked by default: open programs, run commands, terminal with an administrator mode (#105, #13)
7. [ ] Automations (#14, #15, #23, #24), memory (#57)

<img src="docs/assets/divider.svg" alt="" width="100%">

## Much later

- [ ] Step 6 — Installer proven on a clean PC, then offered for download (built; no other PC to try it on for now)
- [ ] Study — R2 sound databases: licences first, no download yet
- Light Spotify (#83), web use in your browser (#84)

<img src="docs/assets/divider.svg" alt="" width="100%">

## Draft app (JavaScript) — blocking fixes only

- [x] File read, create, move, rename, copy; Recycle Bin with confirmation
- [x] Saved journal, new conversation button, sentence bench
- [x] File names resolved by the app, forced tool call (bench 10/10 with Ministral 3 14B)

---

Branches: `feat/*` → `dev/integration` → test → `main`.
