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
- [ ] Better retrieval: section-level chunks, aliases (VF/VO names), re-ranking
- [ ] Read PDF / Word / Excel (text extraction, local)
- [ ] Copy USB ↔ PC with progress and confirmation
- [ ] Restore conversation memory after reload
- [ ] Voice test on real mic, tune silence detection

## Phase 2 — *The Mechanic* (automation basics)
- [ ] `lancer_programme`: launch an allowed app list (permission `lancer`)
- [ ] `tache_planifiee`: create / list / delete Windows scheduled tasks for R2 routines (permission `planifier`)
- [ ] Folder watch: Downloads auto-sort by type/date, with a dry-run preview first
- [ ] Duplicate finder → Recycle Bin with one batch confirmation
- [ ] Rules editor in the drawer (« if a PDF lands in Downloads → move to Documents\PDF »)

## Phase 3 — *The Sentinel* (system awareness)
- [ ] System health: disk space, RAM, CPU/GPU temps, startup apps — R2 warns before trouble
- [ ] Windows toast notifications from R2 (with beeps)
- [ ] Tray icon, global hotkey, starts with Windows (opt-in)
- [ ] Read-only web lookups (weather, news) behind permission `internet`
- [ ] Backup routine: zip a chosen folder to USB on plug-in

## Phase 4 — *The Co-pilot* (full automation)
- [ ] Routines by voice: « R2, mode travail » (open apps, mute notifications, tidy desktop)
- [ ] Daily report: what R2 sorted, cleaned, backed up, and what needs you
- [ ] Learned habits: R2 proposes new rules from the journal; you approve once
- [ ] Plugin skills folder: drop a `skill.js` + permission, R2 learns it
- [ ] Optional bigger model / multi-model routing when hardware allows

## Phase 5 — *Return of the Droid* (polish & share)
- [ ] Signed installer (MSIX/winget), auto-update from GitHub releases
- [ ] English UI option
- [ ] Accessibility pass, small-screen layout, themes (still yellow & blue)
- [ ] More achievements and mini-games

---

Branches: work in `feat/*` → merge to `dev/integration` → test → `main`.
