# Roadmap — from droid to Windows co-pilot

🇬🇧 English · [🇫🇷 Français](ROADMAP.fr.md)

**Destination:** R2 becomes a **manager on top of Windows** — he watches, sorts, launches, cleans and reports, **fully automated**, while every power stays behind a permission you tick and every destructive action behind your OK.

**Principles at every phase**
- One new power = one tool + one permission (default off) + one journal line.
- Destructive = confirmation on screen. Deletion = Recycle Bin.
- Local first. Network only through an explicit permission.
- Each phase ends with a test bench and a release on `main`.

---

## Phase 0 — *A New Hope* ✅ (done)
- [x] Beeps, subtitles synced to beeps, moods, no stage directions
- [x] Local AI (LM Studio + Ministral 3 14B), streaming, ~0.4 s to first word
- [x] File tools: read all drives, write in one zone, Recycle Bin with confirmation
- [x] Permissions panel, journal, USB announcements, mini Explorer
- [x] Local encyclopedia (35 000 pages) + guardrail + weekly update
- [x] One-command installer, `R2.exe`, shortcuts, agent-ready docs

## Phase 1 — *The Archives* (reliability)
- [ ] 30-question lore test bench, target ≥ 90 % correct, 0 invented names
- [x] VF/VO alias table: 265 wiki titles, 690 variants (#36)
- [ ] Better retrieval: section-level chunks (#35), re-ranking (#37)
- [x] Read PDF / Word / Excel (text extraction, local, isolated process) (#9)
- [ ] Copy USB ↔ PC with progress and confirmation
- [x] Restore conversation memory after reload (#11)
- [ ] Complete local memory: summaries, user profile with explicit forget, strict separation from the encyclopedia (#57)
- [x] Security: write zone resolves real paths (junctions, case, UNC) (#32)
- [x] LM Studio watchdog: auto-restart, permission `relance` (#33)
- [x] Bridge contract tests + CI on Windows (#34)
- [ ] Voice test on real mic, tune silence detection

## Phase 2 — *The Mechanic* (automation basics)
- [ ] `lancer_programme`: launch an allowed app list (permission `lancer`)
- [ ] `tache_planifiee`: create / list / delete Windows scheduled tasks for R2 routines (permission `planifier`)
- [ ] Folder watch: Downloads auto-sort by type/date, with a dry-run preview first
- [x] Duplicate finder, read-only report (#16)
- [ ] Duplicates → Recycle Bin with one batch confirmation (#42)
- [x] Rules editor in the drawer: rules saved, not executed yet (#17)
- [ ] Rules executed by the folder watch (#15)

## Phase 3 — *The Sentinel* (system awareness)
- [x] System health in the Chip tab: CPU, RAM, disks (#18)
- [ ] Health: CPU/GPU temps, startup apps, R2 warns before trouble
- [x] Windows toast notifications from R2, permission `notifications` (#19)
- [ ] Tray icon, global hotkey, starts with Windows (opt-in): Tauri shell (#43)
- [ ] Read-only web lookups (weather, news) behind permission `internet`
- [ ] Backup routine: zip a chosen folder to USB on plug-in

## Phase 4 — *The Co-pilot* (full automation)
- [ ] Routines by voice: « R2, mode travail » (open apps, mute notifications, tidy desktop)
- [ ] Daily report: what R2 sorted, cleaned, backed up, and what needs you
- [ ] Learned habits: R2 proposes new rules from the journal; you approve once
- [ ] Plugin skills folder: drop a `skill.js` + permission, R2 learns it
- [ ] Optional bigger model / multi-model routing when hardware allows

## Phase 5 — *Return of the Droid* (polish & share)
- [ ] Installer (MSI), auto-update from GitHub releases (#28)
- [x] English UI option (#29)
- [x] Accessibility pass, small-screen layout (#30)
- [ ] Themes (still yellow & blue) (#59)
- [x] Reaction mini-game + 2 achievements (#31)

## Design track — *The Holocron* (complete Storybook) (#63)
- [ ] S0 Split the UI of `index.html` into vanilla JS modules / Web Components, no visual change, one built file kept
- [ ] S1 Storybook (`@storybook/html-vite`) in `storybook/`, dev only, never shipped in the app
- [ ] S2 Stories for every component and state: moods, subtitles, listening, drawer tabs, confirmation dialog, achievements, FR/EN, themes, small screen
- [ ] S3 Interaction, accessibility and visual tests, run in CI
- [ ] S4 Design system docs (yellow & blue, typography, motion, synthesized sounds) published on GitHub Pages

---

Branches: work in `feat/*` → merge to `dev/integration` → test → `main`.
