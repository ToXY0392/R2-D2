# Roadmap — R2, a file manager for Windows

🇬🇧 English · [🇫🇷 Français](ROADMAP.fr.md)

**Current goal:** one **stable version** of R2 as a desktop file manager: you ask, he copies, moves, renames and recycles your files, in real time. Everything else waits.

**Constraint:** the model file stays under 10 GB, so that R2 runs on many PCs.

**"Stable" means**
1. List, search, create, copy, move, rename and recycle files and folders.
2. R2 really does what he says: at least 9 out of 10 successes on a list of everyday sentences.
3. Every deletion goes to the Recycle Bin, after your on-screen confirmation.
4. A journal of actions that survives a restart.

---

## Now — Stable file manager

- [x] List, search and read every drive, including your user folders
- [x] Create, write, move and rename in user folders, `C:\Dev` and other drives, without confirmation
- [x] Recycle Bin with on-screen confirmation
- [x] Calm assistant: no unsolicited questions, no Star Wars unless asked
- [x] `R2.exe` opens R2 in its own Chrome window
- [x] Copy files and folders (#74)
- [x] New conversation button
- [ ] Model comparison, under 10 GB: Qwen 3.5 9B and Granite 4.2 8B against the current Ministral 3 14B (#87)
- [ ] Reliable actions: retry when R2 announces an action without doing it
- [x] Test bench of everyday file sentences (7/10 on 2026-12-16, target 9/10)
- [x] Persistent action journal (#77)
- [ ] Manual validation on the real PC (voice, confirmation window, USB stick)

## Later — Automations

Only once the file manager is stable: folder watch and sorting (#15), scheduled tasks (#14), launching programs (#13), routines and daily report (#23, #24).

## Later — Integrations

- Light Spotify integration (#83)
- Autonomous web use in the browser you choose, such as Chrome (#84)

## Later — Everything else

Native Tauri shell and MSI installer (merged, not yet validated), themes (#59), local speech-to-text (#44), lore accuracy (#7, #35, #37), memory (#57), Storybook (#63), Rust core (#45 to #47).

---

Branches: `feat/*` → `dev/integration` → test → `main`.
