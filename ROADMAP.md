# Roadmap — R2 for Windows 11

🇬🇧 English · [🇫🇷 Français](ROADMAP.fr.md)

**Goal:** a **stable Windows 11 application** where R2 manages your files. Plan: [docs/PLAN-windows-app.md](docs/PLAN-windows-app.md).

**Constraints:** model file under 10 GB · local first · R2 keeps his look, beeps and calm behaviour.

<img src="docs/assets/divider.svg" alt="" width="100%">

## Now — Rewrite in C# (.NET 10, WPF)

- [x] Step 0 — Try Qwen 3.5 9B on the current app (Ministral 3 14B kept)
- [x] Step 1 — File engine without AI, with journal and undo ([app/](app/README.md))
- [x] Step 2 — Model connection and tool calls, console only (sentence bench 24/25)
- [x] Step 3 — Windows 11 window with R2's look, beeps and subtitles; PDF, DOCX and XLSX reading
- [x] Step 4 — Local speech-to-text with continuous listening
- [x] Step 5 — Permissions and first-run screen
- [x] Interface — console panels, menu drawer with the settings, start-up animation
- [ ] Step 6 — Installer, start with Windows, model downloads (built; not tried on a clean PC)
- [ ] Step 7 — Complete file explorer: browse, act, search and preview, work with R2 ([plan](docs/PLAN-windows-app.md#step-7--the-file-explorer))
- [ ] Study — R2 sound databases: licences first, no download yet

<img src="docs/assets/divider.svg" alt="" width="100%">

## Draft app (JavaScript) — blocking fixes only

- [x] File read, create, move, rename, copy; Recycle Bin with confirmation
- [x] Saved journal, new conversation button, sentence bench
- [x] File names resolved by the app, forced tool call (bench 10/10 with Ministral 3 14B)

<img src="docs/assets/divider.svg" alt="" width="100%">

## Later

- More powers, one box each, unticked by default: open programs, run commands, terminal with an administrator mode (#105)

Automations (#13, #14, #15, #23, #24), light Spotify (#83), web use in your browser (#84), themes (#59), lore (#7, #35, #37), memory (#57).

---

Branches: `feat/*` → `dev/integration` → test → `main`.
