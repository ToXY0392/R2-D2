# AGENTS.md — instructions for AI agents (ChatGPT, Copilot, Claude, Cursor…)

You were given this repository and asked to install or work on **R2-D2**, a local Windows assistant.
Read this file fully before acting. Everything in this repo is in English (code, docs, commits, issues); only the product UI and R2’s subtitles are in French, plus the `.fr.md` translations.

## 0. Direction

The project is being rewritten as a **Windows 11 application in C# / .NET 10 (WPF)**: read [docs/PLAN-windows-app.md](docs/PLAN-windows-app.md) first. Steps 0 to 5, the console interface and reliability are done in `app/` (see [app/README.md](app/README.md); tests: `dotnet test app/R2.slnx`; sentence bench: `dotnet run --project app/R2.Cli -- bench`, results kept in [docs/bench](docs/bench/README.md)). Step 7, the file explorer, is a **work in progress** (browse and act delivered; 7c first version not yet tried on screen; design and 7d to do). The installer (step 6, `installer/build.ps1`) is built and postponed: no other PC to try it on. The JavaScript app described below is a **draft**: blocking fixes only. The next interface is drawn in [docs/design](docs/design/) and is **not** in the app yet; do not describe it as done. Keep R2's look, beeps and calm behaviour. Download nothing (models, sounds, SDKs) without the owner's agreement.

## 1. Install the draft from A to Z

Target: Windows 10/11 x64, PowerShell. Run from the repo root:

```powershell
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

What it does, in order (idempotent — rerun after any error):

1. Hardware check (GPU, RAM, ≥ 15 GB free on C:).
2. Node.js LTS via `winget install OpenJS.NodeJS.LTS` if missing.
3. LM Studio via `winget install ElementLabs.LMStudio` if missing; first launch creates `%USERPROFILE%\.lmstudio\bin\lms.exe`.
4. Model `Ministral-3-14B-Instruct-2512-Q5_K_M.gguf` (9.6 GB) from Hugging Face `mistralai/Ministral-3-14B-Instruct-2512-GGUF` into `%USERPROFILE%\.lmstudio\models\mistralai\…`; restarts LM Studio so it is indexed.
5. Sets user env var `R2_WRITE` only with `-WriteRoot`; by default R2 writes in the user profile (not AppData or dot folders), `C:\Dev` and other drives.
6. `node local/build.js` → `local/index.html`.
7. `node local/encyclo.js --full` → `local/encyclo/` (~20 min, 1 req/s).
8. Compiles `local/exe/R2.exe` (Windows built-in `csc.exe`) and creates **R2-D2** shortcuts.

**Checks after install**
```powershell
& "$env:USERPROFILE\.lmstudio\bin\lms.exe" ls          # lists ministral-3-14b-instruct-2512
.\local\start-r2.ps1                                    # starts LM Studio server + model + bridge
curl http://localhost:8787/api/status                    # "lmstudio":true,"loaded":true
```

**Known pitfalls**
- `lms.exe` missing → the user must open LM Studio once. Ask them; do not try to log in anywhere.
- Model downloaded but not in `lms ls` → restart LM Studio (it indexes manual files only at startup).
- `lms import` can hang: do not use it.
- The app window is Chrome (`--app=`), Edge as a fallback: do not script keystrokes into it.

## 2. Hard rules (do not break)

- **The new app** keeps the same rules: `FileTools` offers and runs only the ticked powers (`Settings`), writes go through `PathGuard`, deletion goes to the Recycle Bin after confirmation in the chat.
- **No secrets**: never type, store or commit passwords, tokens or API keys.
- **Permissions** (`local/server.js`, `PERMS`, `TOOL_PERM`): never give the model a power the user hasn't ticked. Writes stay inside the allowed roots (`safeW`): user profile without AppData/dot folders, C:\Dev, other drives. Deletion = Recycle Bin only: always after on-screen confirmation (`PENDING` → `/api/confirm`).
- **Never commit** what `.gitignore` lists (Edge profile, `autorisations.json`, encyclopedia data, `R2.exe`).
- **Copyright**: no Star Wars logos, music, film audio, opening crawl or artwork. Sounds stay synthesized. No C-3PO voice, no real-voice imitation.
- **Encyclopedia**: wiki `api.php` only, ≤ 1 request/s, never bypass Cloudflare.
- Keep changes minimal; edit `index.html`, then rerun `node local/build.js`.

## 3. Map

| File | Role |
|---|---|
| `index.html` | The whole UI: beeps (Web Audio), subtitles, mood, quiz, drawer. Also runs as a claude.ai artifact (uses `window.claude` when present). |
| `local/build.js` | Injects the local shims (`R2LOCAL`, streaming `/chat`, Edge speech recognition) → `local/index.html`. |
| `local/server.js` | Bridge on `:8787`: LM Studio (`localhost:1234`, OpenAI API, streaming + tool calls), file tools, permissions, Recycle Bin, drive scan, encyclopedia injection, weekly update. |
| `local/encyclo.js` | Wiki download, `--update` update, BM25 search. |
| `local/exe/` | `R2.cs` launcher, `icon.ps1`, `build-exe.ps1`, `shortcuts.ps1`. |
| `local/start-r2.ps1` | Manual start without the exe. |
| `app/` | The Windows 11 application ([app/README.md](app/README.md)). |
| `docs/design/` | Mockup, scripted demo (`demo.js`), storybook, palette. |
| `docs/bench/` | Sentence bench results: add runs, never replace them. |

Tests: `node --test "local/test/*.test.js"` (no LM Studio needed; also run by GitHub Actions on Windows).

Env vars: `R2_PORT`, `R2_LMS`, `R2_PERMS`, `R2_ENCYCLO=0` (tests), `R2_MODEL` (default `ministral-3-14b`), `R2_WRITE`, `R2_ROOT`, `R2_REASONING`.

## 4. Skills

Reusable procedures live in `.claude/skills/*/SKILL.md` (plain Markdown — any agent can follow them):

| Skill | When |
|---|---|
| `r2-install` | install / repair / relaunch |
| `r2-new-skill` | teach R2 a new tool (automation) |
| `r2-encyclopedia` | download, update, tune the archives |
| `plan-and-execute` | plan 3–5 points, validate, then execute |
| `review-and-git` | review the diff, test, Conventional Commit |
| `project-memory` | keep `.claude/SESSION_MEMORY.md` current |
| `economy` | keep sessions cheap and targeted |

## 5. Workflow

Branches: `main` (stable) ← `dev/integration` ← `feat/*` (e.g. `feat/<topic>`).
Work on a `feat/` branch, merge into `dev/integration`, test, then `main`.
`main` and `dev/integration` are protected: changes only through a pull request with green tests.
**Merging:** agents (Claude Code, GitHub Copilot) merge a PR **only when the owner explicitly says so in the chat** for that PR. They then merge it as the owner's account `ToXY0392`, with `gh pr merge <n> --merge`, after the checks are green. Never `--admin`, never a direct push to a protected branch.
`dev/design` is the permanent design branch: taken from `dev/integration`, never deleted. A design change goes to `docs/design/storybook.html` in the same commit as the mockup.
Commits: Conventional Commits (`feat:`, `fix:`, `docs:`…). Next steps: [ROADMAP.md](ROADMAP.md). Priority and steps: see § 0.
