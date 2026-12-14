---
name: review-and-git
description: Pre-commit review for any project - checks the diff, runs tests of the touched files, updates TODO.md if present and drafts a Conventional Commits message. Use when about to commit or push.
---

# Review and Git

## 1. Diff

```bash
git status --short
git diff --stat
git diff
```

Check:
- only the expected files changed (otherwise report it);
- no secrets (`.env`, tokens, keys, `credentials*`) and nothing listed in `.gitignore`;
- no dead code, debug `console.log`, or `TODO` added without reason;
- not on `main`: work on `feat/<slug>` (or `fix/`, `docs/`), merge into `dev/integration`.

## 2. Tests of the touched files

Derive them from `git diff --name-only`, then run the targeted checks (`node --check`, `node --test <file>`, PowerShell parser). Report the real result. Red → no commit.

## 3. TODO / roadmap

Tick finished items in `ROADMAP.md` and close the matching GitHub issue. Update `.claude/SESSION_MEMORY.md` (skill `project-memory`).

## 4. Commit message

Conventional Commits, imperative, ≤ 72 chars, in English:

```
<type>(<scope>): <summary>

<why, 1-3 lines>
```

Types: `feat` `fix` `docs` `test` `chore` `refactor`. Scope = module/folder touched.

## 5. Push

Commit and push **only on explicit request**. Never `--force` or `--no-verify`.
