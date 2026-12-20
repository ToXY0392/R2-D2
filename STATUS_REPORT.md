# R2-D2 — Status report

> Date: 2026-12-17 · Repository: https://github.com/ToXY0392/R2-D2 · Read `AGENTS.md` before changing anything.

## Direction

Rewrite as a stable Windows 11 application in C# / .NET 10 (WPF), with Ministral 3 14B: [docs/PLAN-windows-app.md](docs/PLAN-windows-app.md). **Steps 0 to 5, the console interface and reliability are done**. **Step 7, the file explorer, is a work in progress**: it lives in the menu drawer and can browse (drives, sticks, tree, list and icons) and act (open, copy, move, rename, Recycle Bin, undo, drag and drop); long copies and moves show a yellow bar in the conversation. 121 tests. Folder copies are now planned first and run several files at once, as many as the disk allows (10 000 small files on NVMe: 5.1 s to 1.9 s; not yet tried on a stick or a network drive). Plugins installed for development: security-guidance, context7, frontend-design, hyperframes, ui-ux-pro-max, diagram-design. Sentence bench ([results](docs/bench/README.md)): 34/40 in its folder inside the repository (37/40 with the former one on the Desktop: the model is sensitive to long paths). Next: finish step 7 (design, search and preview, work with R2). Step 6, the installer, is built (`installer/build.ps1`) and postponed: no other PC to try it on.

Known limits of the new app: an ambiguous sentence ("I want to find note.txt in Archive without removing it") only searches instead of copying; the installer has not succeeded on a clean PC and no release is published for download; in the explorer, column sorting, tree expansion and most keyboard shortcuts were not tried on screen; a move to another drive was only checked by tests; on a slow USB stick, stopping a copy can take a minute; the small-window layout is barely checked. The date is given to the model only with questions about time, because on file requests it lowered the bench.

## Current draft

`local/build.js` builds `local/index.html`, served by `local/server.js` on :8787, opened by `R2.exe` in a Chrome app window (Edge fallback). Model: Ministral 3 14B in LM Studio on :1234, temperature 0.15, 1024 tokens max.

- 57 automated tests pass (fake model).
- File sentence bench on the real model (`node local/test/bench-files.js`): 10/10 twice. The fixes were tuned on these same 10 sentences, so new phrasings are still unmeasured.

## Known issues of the draft

1. The model may write "done" or "I am moving it" before the tool has run. R2 then forces the tool call, but the early text stays on screen.
2. The sentence bench covers 10 file sentences only; search, reading and conversation are not measured.
3. The bench works in `Desktop\\R2 bench`; set `R2_WRITE` to that folder on the server so a wrong path cannot reach other files.
4. Speech recognition needs the browser's online service; it failed with `network` outside Chrome (#96).
5. The Tauri shell and MSI installer are not validated: the MSI needs Node on the PC and the updater key is empty (#97).

Fixed: the model guessed paths. The bridge now resolves files and folders from the names the user says, and asks when several match.
