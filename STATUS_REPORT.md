# R2-D2 — Status report

> Date: 2026-12-16 · Repository: https://github.com/ToXY0392/R2-D2 · Read `AGENTS.md` before changing anything.

## Direction

Rewrite as a stable Windows 11 application in C# / .NET 10 (WPF), with Ministral 3 14B: [docs/PLAN-windows-app.md](docs/PLAN-windows-app.md). **Steps 0 to 5 and the console interface are done**: file engine, model, window, document reading, local speech-to-text (click to talk, live preview), permission boxes and first-run screen, holographic panels, menu drawer and start-up animation (`app/`, `dotnet test app/R2.slnx`, 82 tests). Sentence bench (`dotnet run --project app/R2.Cli -- bench`): 24/25 on the last run; 20 of the sentences were used for tuning. A reply claiming an action that was not done is now corrected. Next: the bench with real sentences (#117), then the file explorer (step 7). Step 6, the installer, is built (`installer/build.ps1`) and postponed: no other PC to try it on.

Known limits of the new app: an ambiguous sentence ("I want to find note.txt in Archive without removing it") only searches instead of copying; the installer has not succeeded on a clean PC and no release is published for download; the undo button, the Recycle Bin acceptance button and most motion of the new interface have not been clicked in tests; the small-window layout is barely checked. The date is given to the model only with questions about time, because on file requests it lowered the bench.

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
