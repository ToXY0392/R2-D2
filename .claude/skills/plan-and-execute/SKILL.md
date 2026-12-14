---
name: plan-and-execute
description: Two-phase workflow for any project - a short 3-5 point plan validated by the user before any edit, then incremental execution checked by targeted tests. Use when starting any non-trivial feature, fix or refactor.
---

# Plan, then execute

## Phase 1 — Plan (no edits)

1. Read only the relevant code (see skill `economy`).
2. Write a plan of **3 to 5 points** max:
   - goal in one line
   - files touched (exact paths)
   - numbered steps
   - targeted test(s) that will prove the result
   - risks / unknowns
3. **STOP. Wait for explicit approval.** No edit before "ok".

Plan touching more than 3 files → say so first.

## Phase 2 — Incremental execution

For each step:
1. Targeted edit (minimal diff).
2. Targeted test (`node --check <file>`, `node --test <file>`, PowerShell parse check…).
3. Green → next step. Red → fix before moving on; 2 failures in a row → stop and report the real output.

Deviation from the plan (unexpected file, different approach) → back to Phase 1, ask again.

## End

- Never claim "done / green" without fresh command output.
- Report: steps done, tests run + real result, what is left.
- Update `.claude/SESSION_MEMORY.md` (skill `project-memory`).
