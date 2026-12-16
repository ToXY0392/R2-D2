# R2-D2 — Status report

> Date: 2026-12-16 · Repository: https://github.com/ToXY0392/R2-D2 · Read `AGENTS.md` before changing anything.

## Goal

A stable desktop **file manager** driven by chat or voice. See [ROADMAP.md](ROADMAP.md).

## Runtime

`local/build.js` builds `local/index.html`, served by `local/server.js` on :8787, opened by `R2.exe` in a Chrome app window (Edge fallback). Model: Ministral 3 14B in LM Studio on :1234, temperature 0.15, 1024 tokens max.

## Verified on 2026-12-16

- 55 automated tests pass (fake model).
- File sentence bench on the real model (`node local/test/bench-files.js`): 7/10, target 9/10. Failures: a guessed path, and a deletion that was never requested to the tool.
- Real model: listing the Desktop and Downloads, finding a folder by name, and the delete confirmation request work.

## Known issues

1. **Actions depend on wording.** "In folder X, move file into Y" succeeded 3/3; "Move file into folder Y of X" succeeded 0/3: the model found the file, announced the move and stopped.
2. The model guesses paths; a wrong destination can put a file in an unexpected folder (moves never overwrite).
3. The bench acts on the real Desktop: check for stray files after a run.
4. Browser speech recognition needs an online service; it failed with `network` outside Chrome.
5. The native shell and MSI installer are merged but not validated; the microphone is untested there.

## Next: model comparison (#87)

Under 10 GB: Qwen 3.5 9B (~6.2 GB) and Granite 4.2 8B (~5.4 GB, tool use and French to be checked) against Ministral 3 14B (7/10). Not downloaded yet.

## Direction (2026-12-16)

Rewrite in C# / .NET 10 (WPF) with Qwen 3.5 9B: [docs/PLAN-windows-app.md](docs/PLAN-windows-app.md). Nothing downloaded or started.
