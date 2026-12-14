# Specifications — R2-D2

🇬🇧 English · [🇫🇷 Français](SPECIFICATIONS.fr.md)

> Version 1.0 · 2026-12-14 · Unofficial fan project · Product language: French

## 1. Context and goal

R2-D2 is a **local** Windows assistant with the look and personality of the Star Wars droid.
**End goal:** a **manager on top of Windows**, fully automated (sort, watch, launch, back up, warn), driven by voice or keyboard, with no cloud, where the user keeps control of every power.

## 2. Users

| Profile | Need |
|---|---|
| PC owner | Talk to R2, delegate file tasks and Windows routines |
| Star Wars fan | Ask reliable questions about the universe, play (quiz, achievements) |
| AI agent (ChatGPT, Copilot, Claude…) | Install and evolve the project from the repository name alone |

## 3. Scope

**In:** local Windows app, local AI, local encyclopedia, file tools, automations (per the roadmap), installer.
**Out:** online service, user accounts, data sent to third parties, protected Star Wars content (logos, music, film audio, artwork, opening crawl), C-3PO voice or real-voice imitation, ships and explosions in visuals.

## 4. Functional requirements

### 4.1 Dialogue
| Ref. | Requirement | Status |
|---|---|---|
| F1 | R2 answers in synthesized beeps; meaning is given by a yellow French subtitle | ✅ |
| F2 | The subtitle appears word by word, synced to the beep duration | ✅ |
| F3 | 9 moods (joy, proud, curious, mocking, sad, fear, anger, scream, whisper) shown by waveform and sound | ✅ |
| F4 | No stage directions or tone descriptions in subtitles | ✅ |
| F5 | Keyboard input; voice input via the holo headset: sent after 2.5 s of silence, listening stops after 15 s | ✅ |
| F6 | One continuous conversation, kept between sessions | ⚠️ restore to fix |
| F7 | Personality: loyal, stubborn, mischievous, warm with the user, never condescending, never "assistant-like" | ✅ |

### 4.2 Universe knowledge
| Ref. | Requirement | Status |
|---|---|---|
| C1 | Local encyclopedia (French Star Wars Wiki, ~35,000 pages) searched for every question | ✅ |
| C2 | Missing or doubtful information: « Rien dans la base de données », never invented | ✅ |
| C3 | Weekly incremental update, can be disabled | ✅ |
| C4 | 30-question test bench: ≥ 90 % correct, 0 invented names | ⏳ Phase 1 |

### 4.3 Files and system
| Ref. | Requirement | Status |
|---|---|---|
| S1 | Read, list and search every present drive (USB sticks included) | ✅ |
| S2 | Write, create, move **only** inside the configured write zone | ✅ |
| S3 | Delete **only** to the Recycle Bin, **after on-screen confirmation every time** | ✅ |
| S4 | Announce USB drives plugged in / removed | ✅ |
| S5 | Mini Explorer (quick access, drives, preview, open, "ask R2") | ✅ |
| S6 | Journal of every action | ✅ |
| S7 | Read PDF / Word / Excel; copy USB ↔ PC | ⏳ Phase 1 |
| S8 | Launch programs, scheduled tasks, folder watch & sorting, duplicates | ⏳ Phase 2 |
| S9 | System health, Windows notifications, tray icon, read-only web | ⏳ Phase 3 |
| S10 | Voice routines, daily report, learned rules, pluggable skills | ⏳ Phase 4 |

### 4.4 Interface
| Ref. | Requirement | Status |
|---|---|---|
| U1 | Colors: yellow (#ffe066) and holo blue (#6fd8ff) on a dark space background | ✅ |
| U2 | Readable on every screen, from 1280×800 to 2560×1440 (scaling) | ✅ |
| U3 | Control center drawer (R2 silhouette button) that shifts the conversation, hologram-style opening | ✅ |
| U4 | Tabs: R2 (name, volume, achievements), Files, Chip (model status), System (permissions, autostart) | ✅ |
| U5 | Achievements: "The creator" (10-question quiz), X / Y counter; more mini-games to come | ✅ / ⏳ |
| U6 | Honors Windows "reduce animations" | ✅ |

## 5. Non-functional requirements

| Ref. | Requirement | Target |
|---|---|---|
| N1 | 100 % local, no API key, no subscription | ✅ |
| N2 | First word on screen | < 1.5 s (measured ~0.4 s) |
| N3 | Model throughput | ≥ 12 tokens/s on a 16 GB GPU (measured ~16) |
| N4 | Encyclopedia search | < 50 ms (measured 1–10 ms) |
| N5 | Minimum hardware | Windows 10 x64, 16 GB RAM, 15 GB free; recommended GPU 12–16 GB VRAM |
| N6 | Installation | One command (`install.ps1`), re-runnable, doable by an AI agent alone |
| N7 | Network | Only: model download, encyclopedia updates (≤ 1 request/s) |

## 6. Security and permissions

- Every power maps to a **permission** ticked by the user in System → Permissions; an unauthorized tool is not even offered to the model.
- Every new permission is **off by default**.
- Every destructive action requires **on-screen confirmation**; deletion always goes to the Recycle Bin.
- No password, token or key is ever typed, stored or published.
- Personal data (browser profile, settings, encyclopedia, executable) is never versioned.

## 7. Technical architecture

| Component | Technology |
|---|---|
| Interface | `index.html` (HTML/CSS/JS, Web Audio, browser speech recognition) |
| Window | `R2.exe` (C#) → Microsoft Edge in app mode |
| Bridge | `local/server.js` (Node.js, port 8787) |
| AI | LM Studio (OpenAI-compatible API, port 1234) + Ministral 3 14B Instruct Q5_K_M |
| Encyclopedia | `local/encyclo.js` (MediaWiki API, BM25 search) |
| Installation | `install.ps1` (winget, curl, csc) |

## 8. Deliverables

- Public GitHub repository `ToXY0392/R2-D2`: code, installer, README (EN + FR), `AGENTS.md`, `SKILLS.md`, roadmap (EN + FR), these specifications, agent skills (`.claude/skills/`), GitHub Project "R2-D2 Roadmap".
- Branches: `main` (stable) ← `dev/integration` ← `feat/*` (e.g. `feat/design`).

## 9. Acceptance criteria (per phase)

1. `install.ps1` runs without error on a fresh machine, then a second time without breaking anything.
2. `/api/status` reports LM Studio online and the model loaded.
3. Lore test bench at target level (C4).
4. Every new tool: dedicated permission, journal entry, confirmation if destructive, manual test in the app.
5. Visual check at 1280×800 and 2560×1440.

## 10. Planning

See [ROADMAP.md](ROADMAP.md) and the GitHub Project: Phase 0 (done) → 1 Archives → 2 Mechanic → 3 Sentinel → 4 Co-pilot → 5 Return of the Droid.

## 11. Legal

Non-commercial fan project. Star Wars and R2-D2 are trademarks of Lucasfilm Ltd. Encyclopedia: French Star Wars Wiki, CC BY-SA 3.0, not redistributed. Model: Mistral AI, Apache 2.0. Code: MIT.
