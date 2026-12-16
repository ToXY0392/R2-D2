# R2-D2 — Status report

> Date: 2026-12-16 · Repository: https://github.com/ToXY0392/R2-D2 · Read `AGENTS.md` before changing anything.

## Direction

Rewrite as a stable Windows 11 application in C# / .NET 10 (WPF), with Qwen 3.5 9B: [docs/PLAN-windows-app.md](docs/PLAN-windows-app.md). **Step 1 is done** (`app/`, `dotnet test app/R2.slnx`). Next: step 0 (#92, needs the owner's agreement to download the model), then step 2.

## Current draft

`local/build.js` builds `local/index.html`, served by `local/server.js` on :8787, opened by `R2.exe` in a Chrome app window (Edge fallback). Model: Ministral 3 14B in LM Studio on :1234, temperature 0.15, 1024 tokens max.

- 56 automated tests pass (fake model).
- File sentence bench on the real model (`node local/test/bench-files.js`): 7/10.

## Known issues of the draft

1. Actions depend on wording: the model sometimes announces an action and does not run it.
2. The model guesses paths; a file can land in an unexpected folder (moves never overwrite).
3. The bench acts on the real Desktop: check for stray files after a run.
4. Speech recognition needs the browser's online service; it failed with `network` outside Chrome.
5. The Tauri shell and MSI installer are not validated: the MSI needs Node on the PC and the updater key is empty.
