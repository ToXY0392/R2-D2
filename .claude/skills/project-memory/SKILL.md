---
name: project-memory
description: Maintains .claude/SESSION_MEMORY.md in the current project (current work, decisions, next steps, known pitfalls) so context survives /clear. Use when starting a session (read it), and when finishing a task or before /clear or /compact (update it).
---

# Project memory

File: `.claude/SESSION_MEMORY.md` at the project root (≤ 60 lines, terse). Create it if missing. It is git-ignored.

## Session start

Read `.claude/SESSION_MEMORY.md` + `git status` + `git log --oneline -5`. Report any mismatch (different branch, step already committed).

## Update (end of task, before /clear or /compact)

Rewrite the file with exactly this structure:

```markdown
# Session memory
_Updated: YYYY-MM-DD · branch: <branch>_

## In progress
- <task> — <state: done / blocked / in progress> — <key files>

## Decisions
- <date> <decision> — why: <reason>

## Next steps
1. <concrete action + command/test>

## Known pitfalls
- <pitfall> → <workaround>
```

## Rules

- Absolute dates only.
- No code, no logs: pointers only (`file.js:line`, commit SHA).
- Remove what is done and committed (git already records it). Keep decisions that still hold.
- Never write secrets, tokens, passwords or credentials.
