---
name: economy
description: Keeps agent sessions cheap on any project - model routing (mid-size model by default, small model for lookups, largest model only on request), targeted reads instead of repo-wide scans, targeted tests, /compact or /clear between tasks. Use when starting a task or when the context is getting large.
---

# Economy

## Model routing

| Task | Model |
|------|-------|
| Default (code, debug, editing) | **Sonnet** (or equivalent mid-size model) |
| Simple search, reading, grep, file summary | **Haiku** (subagent `Explore` / `model: "haiku"`) |
| Complex architecture, heavy reasoning | **Opus — only on explicit request** |

Never start a large-model subagent on your own initiative.

## Targeted reading

- Forbidden: `find .` / `ls -R` / unscoped grep over the whole repo. Exclude noise: `node_modules/`, `build/`, `dist/`, `.git/`, `local/encyclo/`, `local/exe/profil*/`.
- Scope every search: a folder path and a useful glob (`*.js`, `*.ps1`…).
- Read with offset/limit when the area is known. Never re-read a file already read.
- Never read build artifacts, binaries, lockfiles or full logs; filter them (`tail`, `grep`).
- Tests: run the targeted test of the changed file, never the whole suite while iterating.

## Context

- End of task → update `.claude/SESSION_MEMORY.md` (skill `project-memory`), then suggest `/clear`.
- Same task but long context → suggest `/compact`.
- Large tool outputs → summarize, never copy.
