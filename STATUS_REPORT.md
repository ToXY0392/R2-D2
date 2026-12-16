# R2-D2 — Status report

> Date: 2026-12-16 · Repository: https://github.com/ToXY0392/R2-D2 · Read `AGENTS.md` before changing anything.

## Goal

A stable desktop **file manager** driven by chat or voice. See [ROADMAP.md](ROADMAP.md).

## Runtime

`local/build.js` builds `local/index.html`, served by `local/server.js` on :8787, opened by `R2.exe` in a Chrome app window (Edge fallback). Model: Ministral 3 14B in LM Studio on :1234, temperature 0.15, 1024 tokens max.

## Verified on 2026-12-16

- 51 automated tests pass (fake model).
- Real model: listing the Desktop and Downloads, finding a folder by name, and the delete confirmation request work.

## Known issues

1. **Actions depend on wording.** "In folder X, move file into Y" succeeded 3/3; "Move file into folder Y of X" succeeded 0/3: the model found the file, announced the move and stopped.
2. **No copy tool** yet.
3. **Journal** is lost when the server restarts.
4. Browser speech recognition needs an online service; it failed with `network` outside Chrome.
5. The native shell and MSI installer are merged but not validated; the microphone is untested there.
