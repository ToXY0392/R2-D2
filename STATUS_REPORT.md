# R2-D2 — Status report

> Date: 2026-12-14 · Repository: https://github.com/ToXY0392/R2-D2 (public, branch `feat/design`) · Roadmap: https://github.com/users/ToXY0392/projects/5
> Audience: an AI agent (e.g. Gemini) taking over or reviewing the project. Read `AGENTS.md` before changing anything.

## 1. What the app is

A **local Windows assistant** styled as R2-D2 (unofficial fan project).
- R2 answers in **synthesized beeps** (Web Audio); the meaning is shown as a **yellow French subtitle**, revealed word by word in sync with the beeps.
- He is a **Star Wars encyclopedia** backed by a local copy of the French Star Wars Wiki.
- He can **manage files** on the PC through permission-gated tools.
- Long-term goal: a **fully automated manager on top of Windows** (see `ROADMAP.md`).
- Product language: **French** (UI, subtitles, prompts). Repository language: **English**.

## 2. Two runtimes, one codebase

| Runtime | How | Brain | Mic |
|---|---|---|---|
| **claude.ai artifact** (private) | `index.html` published as-is | `window.claude` sample capability | claude.ai dictation |
| **Local Windows app** (main target) | `local/build.js` → `local/index.html`, served by `local/server.js` on :8787, opened by `R2.exe` in an Edge `--app` window | LM Studio on :1234, **Ministral 3 14B Instruct 2512 Q5_K_M** (`ministral-3-14b`), temperature 0.15 | Edge `webkitSpeechRecognition`, auto-restarted |

Edit `index.html` only, then run `node local/build.js`.

## 3. Architecture

```
index.html          UI, beep synth, subtitle pipeline, moods, quiz/achievements, control-center drawer
local/build.js      injects local shims (R2LOCAL, streaming /chat, speech recognition)
local/server.js     bridge: LM Studio streaming + tool calls, permissions, Recycle Bin queue,
                    drive scan (3 s), encyclopedia injection, weekly update, drawer API
local/encyclo.js    wiki download (--full), incremental update (--update), BM25 search
local/exe/          R2.cs launcher, icon.ps1, build-exe.ps1, shortcuts.ps1
install.ps1         one-command install (Node, LM Studio, model, encyclopedia, exe, shortcuts)
```

Bridge API: `/chat`, `/api/status`, `/api/ls`, `/api/read`, `/api/open`, `/api/journal`, `/api/perms`, `/api/pending`, `/api/confirm`, `/api/places`, `/api/drives`, `/api/autostart`, `/api/encyclo`.

## 4. Features — current state

| Area | State | Notes |
|---|---|---|
| Beeps + subtitles | ✅ | Beep count is proportional to word count; the next sentence starts when the beeps end; markdown stripped; stage directions filtered (regex `DIDA`/`DIDA0` + prompt rule) |
| Streaming | ✅ | First word ~0.4 s, ~16 tok/s on an AMD RX 7900 GRE 16 GB |
| Personality | ✅ | Rebalanced: warm with the user, teasing in small doses, never condescending |
| Voice input | ✅ | Single holo-headset button: sends after 2.5 s of silence, hard stop at 15 s; no listening hint text. **Not tested with a real voice** |
| Keyboard input | ✅ | |
| Encyclopedia | ✅ | 35,253 pages (40 MB), BM25 in 1–10 ms; top hits injected with a « Rien dans la base de données » rule; threshold `max(8, top*0.45)` |
| Encyclopedia update | ✅ | Weekly, behind the `encyclo` permission; manual button in the drawer |
| File tools | ✅ | `lister_lecteurs`, `lister_dossier`, `lire_fichier`, `chercher` (read: all drives); `creer_dossier`, `ecrire_fichier`, `deplacer` (write: `R2_WRITE`, default `C:\Dev\Projects`); `supprimer` → Recycle Bin after an on-screen modal |
| Permissions | ✅ | `lire`, `ecrire` on; `supprimer` off; `encyclo` on. Unauthorized tools are not offered to the model |
| USB detection | ✅ | R2 announces drives being plugged in or removed |
| Control center | ✅ | Vertical-rail drawer that pushes the conversation aside; hologram opening animation; R2-silhouette button. Tabs: R2 (name, volume, achievements), Files (mini Explorer), Chip (model status, speed, encyclopedia), System (permissions, autostart) |
| Achievements | ✅ | "Le créateur": a 10-question quiz reveals the creator's name (ToXY), hidden in droid glyphs until then |
| Responsive | ✅ | `--ui` scale; checked at 1280×800 |
| Installer | ⚠️ | `install.ps1` parses and each step was tested separately; **never run end to end on a fresh machine** |

## 5. Known issues / risks

1. **Lore accuracy:** the encyclopedia removed invented names (the trap question gives « Rien dans la base de données »), but Ministral 14B still **mixes films**. Example: Han frozen in carbonite placed on Hoth instead of Bespin. A 30-question benchmark has not been run yet.
2. **Conversation memory:** `r2_hist` is saved, but apparently not reloaded on start (the Chip tab shows « Mémoire 1 messages »). To fix.
3. **LM Studio can stop:** the UI then shows « R2 a grillé un fusible ». Fix: `lms server start` + `lms load` (`start-r2.ps1` or `R2.exe` does this). There is no auto-recovery in the bridge yet.
4. **LM Studio indexing:** manually placed GGUF files appear only after an LM Studio restart, and `lms import` can hang (both handled in the installer).
5. **Quiz progress** is stored per browser profile (localStorage), so the claude.ai artifact and the local app are independent.
6. Some dead CSS for the removed `#call`/`#mic` variants remains in `index.html`.

## 6. Hard constraints (must keep)

- No paid API key; everything runs locally.
- No Star Wars logos, music, film audio, crawl or artwork; synthesized sounds only. No C-3PO, no real-voice imitation, no ships or explosions in the visuals.
- Never type or commit secrets. Never commit `.gitignore` items (Edge profile, `autorisations.json`, encyclopedia data, `R2.exe`).
- Writes stay inside `WRITE_ROOT`. Deletion = Recycle Bin + on-screen confirmation. A new power needs a new permission, off by default.
- Encyclopedia: `api.php` only, ≤ 1 request/s, never bypass Cloudflare.

## 7. Next steps (Phase 1 — The Archives)

1. Run a 30-question lore benchmark; target ≥ 90 % correct, 0 invented names. Improve retrieval: section-level chunks, VF/VO aliases, re-ranking.
2. Restore conversation memory after reload.
3. Read PDF / Word / Excel; copy USB ↔ PC.
4. Auto-restart LM Studio from the bridge when `ECONNREFUSED`.
5. Real-voice test of the headset mic.
6. End-to-end `install.ps1` run on a clean Windows VM.

Then Phase 2 (programs, scheduled tasks, folder watch). Full list: `ROADMAP.md` and the GitHub Project (31 issues, 6 milestones).

## 8. Workflow

Branches: `feat/*` → `dev/integration` → `main`. Conventional Commits in English. Agent skills: `.claude/skills/` (`r2-install`, `r2-new-skill`, `r2-encyclopedia`, `plan-and-execute`, `review-and-git`, `project-memory`, `economy`). The owner wants terse answers in French, minimal changes, and a plan validated before any edit that touches more than 3 files.
