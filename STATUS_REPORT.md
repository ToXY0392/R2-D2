# R2-D2 — Status report

> Date: 2026-12-16 · Repository: https://github.com/ToXY0392/R2-D2 · Read `AGENTS.md` before changing anything.

## Direction

Rewrite as a stable Windows 11 application in C# / .NET 10 (WPF), with Ministral 3 14B: [docs/PLAN-windows-app.md](docs/PLAN-windows-app.md). **Steps 0, 1 and 2 are done** (model trial; file engine; model connection in `app/`, `dotnet test app/R2.slnx`). Step 2 bench (`dotnet run --project app/R2.Cli -- bench`): 24/25 on each of three runs; 20 of the sentences were used for tuning. Built locally and not published yet: the window (step 3, in testing), PDF, DOCX and XLSX reading, and continuous local speech-to-text (step 4, confirmed by the owner). Next: step 5 (permissions and first-run screen), then the installer (step 6). The new app has no permission boxes yet.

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
