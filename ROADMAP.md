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
- [x] State card — logic lamps that follow his voice and mood; progress of long copies and moves in the chat; deletion asked on one line, grumpily
- [x] Reliability — R2 never announces an action that was not done (#139); bench with the owner's real sentences (#117)

<img src="docs/assets/divider.svg" alt="" width="100%">

## Next, in this order

1. [ ] **Spotify in the application** (#83). The mini player is drawn in the mockup. Spotify's developer policy forbids an assistant that lets the user control Spotify by voice, so the approach is to be decided before any code (Windows media controls are one option)
2. [ ] **Port the new design to the app**: conversation without bubbles (cards only for copy and deletion), header, running tasks, chat bar, menu drawer, windows inside R2 ([mockup](docs/design/maquette-r2.html), [storybook](docs/design/storybook.html))
3. [ ] Wire in what is coded and tested but not visible yet: daily report (#24), folder watch (#15), ZIP backup (#22), explorer selection sent to the model (#143), learned habits (#25)
4. [ ] **Step 7, file explorer: work in progress** ([plan](docs/PLAN-windows-app.md#step-7--the-file-explorer))
   - 7a browse and 7b act: first version delivered (#140, #141); design and layout to review
   - 7c search and preview (#142): first version delivered, not yet tried on screen; then 7d work with R2 (#143): the logic is written, not wired into the window
   - [x] Faster copies of folders (rustyfiles method, our own C# code): the plan is made before the first byte (big files over 8 MB first, small ones alternating between folders), then several files are copied at once, as many as the disk allows (1 for hard disk or stick, 2 network, up to 16 NVMe; the slower of source and destination counts). Same-drive moves stay a single rename. Yellow bar, Stop, undo journal and allowed folders unchanged. Bench, 10 000 small files on NVMe: 5.1 s one at a time, 1.9 s in parallel
   - [ ] Try it on a stick and a network drive, and keep the bench in `docs/bench`
   - [ ] Design review of the explorer with the `frontend-design` and `ui-ux-pro-max` plugins; diagrams for the docs with `diagram-design`
5. [ ] Design: home screen and animation (#172) — ported to the app and checked on screen (branches `design/home-screen-refresh`, `design/chat-bar`): opening on the state card with the mood name, frameless card, conversation sides, copy and trash cards, answer keys, chat bar (the mic opens into a capsule with the lamp wave while listening, the send plate turns yellow with text, multiline input: Enter sends, Shift+Enter new line), markdown window with a COPY key, replies laid out in colours (title, numbers, labels), clickable paths and web links, gear key on the home screen, drawer, keys and settings controls as simple blue-lined cards; R2 can show and create markdown files (tools `afficher_markdown`, `creer_markdown`). The drop-downs now have R2's style (not judged yet). Left: animated background, glide of the card at start-up, animated divider; the new design (item 2) replaces part of this
6. [ ] Everyday speech: context, loose names, the user's words — in progress: 1085-sentence bench (776 passed on 2026-12-18), fixes under way (#144)
7. [ ] R2 and Windows: the bickering couple
8. [ ] Before adding powers: tools loaded by context (files, mail, GitHub) so the model is not flooded; a sentence bench per tool group (#169; the tool groups exist, behaviour unchanged by default)
9. [ ] More powers, one box each, unticked by default: open programs, run commands, terminal with an administrator mode (#105, #13)
   - [ ] Before the first of these powers: `security-guidance` plugin reviews every change to code that moves, renames or deletes (installed); `context7` checks .NET 10, WPF and LM Studio APIs before coding (installed)
   - Program launching first: a closed list detected from the Start menu and the Store, no arguments, user aliases, choices shown when several programs fit, journal
   - Then: file + program, folder in an editor, profiles ("work mode") together with automations
10. [ ] Read-only mail: R2 lists the mailbox (IMAP first, then Gmail and Outlook), one box per provider, unticked by default (#170)
11. [ ] Controlled GitHub, one box per tier, unticked by default: read, then soft write, then local git, then push and PR (never merge or destructive actions) (#171)
   - Coded frame, not left to the model: closed tool list, allowed repositories, protected `main`, confirmation in the chat, GitHub content treated as data, journal
   - A GitHub sentence bench per tier before enabling it
12. [ ] Automations (#14, #15, #23, #24), memory (#57)

<img src="docs/assets/divider.svg" alt="" width="100%">

## Much later

- [ ] Step 6 — Installer proven on a clean PC, then offered for download (built; no other PC to try it on for now)
- [ ] Study — R2 sound databases: licences first, no download yet
- [ ] Demo videos with the `hyperframes` plugin (installed), once the explorer is done
- Web use in your browser (#84)

<img src="docs/assets/divider.svg" alt="" width="100%">

## Draft app (JavaScript) — blocking fixes only

- [x] File read, create, move, rename, copy; Recycle Bin with confirmation
- [x] Saved journal, new conversation button, sentence bench
- [x] File names resolved by the app, forced tool call (bench 10/10 with Ministral 3 14B)

---

Branches: `feat/*` → `dev/integration` → test → `main`.
