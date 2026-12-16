# Copilot queue

> **Closed (2026-12-16).** These tasks belonged to the JavaScript draft. Do not start work from this file; see [PLAN-windows-app.md](PLAN-windows-app.md).

Roadmap issues delegated to GitHub Copilot (VS Code, Agent mode). One issue per run, one branch per issue.
Everything not listed here stays with Claude Code (security, file-moving tools, lore accuracy, Rust core) or needs the owner (real mic, clean VM).

## Rules for every task

- Read `AGENTS.md` first. Hard rules there win over anything in an issue.
- Branch: `feat/copilot-<issue>` from `dev/integration`. Never push to `main`, `dev/integration` or `feat/design`.
- Repo text in English. UI strings and R2's subtitles stay French.
- No Star Wars logos, music, film audio, artwork or crawl. Sounds are synthesized only. No real voice imitation.
- Never weaken: the write zone (`safeW`), the permission checks (`PERMS` / `TOOL_PERM`), the Recycle Bin confirmation queue.
- A new tool must be gated by a permission in the System tab, off by default if it changes anything on disk.
- Do not touch: `local/encyclo.js`, `local/alias.json`, the system prompt, `.github/workflows/`.
- Before committing: `node --check local/server.js`, `node local/build.js`, `node --test "local/test/*.test.js"` all green. Add a test for the new behavior in `local/test/`.
- Commit message: Conventional Commits, ending with `Closes #<issue>`. Then open a PR to `dev/integration`. Merge it only if the owner explicitly says so in the chat, as `ToXY0392`, with `gh pr merge <n> --merge` once the checks are green (see AGENTS.md § 5).

## Queue (in this order)

| Order | Issue | Task | Done when |
|---|---|---|---|
| 1 | #19 | Windows toast notifications (bridge → PowerShell toast, French text) | A test calls the notify helper with a fake runner; toast shows on the owner's PC |
| 2 | #9 | Read PDF / DOCX / XLSX as text (`lire_fichier` extension, read tier) | Tests on tiny fixture files in `local/test/fixtures/` |
| 3 | #16 | Duplicate finder (size, then hash; read-only report) | Test on a temp folder with known duplicates; nothing deleted |
| 4 | #18 | System health monitor (disk, RAM, CPU load; read-only) in the Chip tab | `/api/health` contract test; values shown in the Chip tab |
| 5 | #17 | Rules editor in the drawer (UI only, saves to a local JSON) | Rules saved and reloaded; JSON is in `.gitignore` |
| 6 | #29 | English UI option (toggle in System; French stays default) | Every visible label switches; subtitles stay French unless toggled |
| 7 | #30 | Accessibility pass, small-screen layout, themes (yellow & blue kept) | Usable at 1280x800 and 768 px wide; focus visible; reduced-motion respected |
| 8 | #31 | More achievements and mini-games | New items appear in the existing achievements list; no new assets from films |
| 9 | #43 | Tauri shell in `native/`: WebView2 window on `http://localhost:8787`, starts `node local/server.js` if not running, tray icon, global hotkey, opt-in start with Windows (also closes #20) | Window opens without Edge; all tests green |
| 10 | #28 | MSI installer + auto-update from GitHub releases (Tauri bundler) | MSI installs and launches R2; update check points to this repo's releases |
