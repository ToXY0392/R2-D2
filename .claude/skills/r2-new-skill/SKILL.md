---
name: r2-new-skill
description: Teach R2 a new capability (a new tool he can call: read PDFs, schedule a task, watch a folder, launch a program…). Use when adding any automation skill to the local bridge.
---

> Applies to the JavaScript draft only, which gets blocking fixes. New capabilities belong to the C# rewrite (`docs/PLAN-windows-app.md`) and wait until it is stable.

# Teach R2 a new skill

All R2 skills are **tools** in `local/server.js`, exposed to the model through the OpenAI-compatible `tools` API of LM Studio.

1. **Add the tool** to the `TOOLS` object:
   ```js
   mon_outil: {
     desc: 'One clear French sentence: what it does, and its limits.',
     params: { chemin: 'string' },
     run: ({ chemin }) => { /* return a short French string */ }
   }
   ```
   - Paths: read with `safe(p)`, write with `safeW(p)` (inside `WRITE_ROOT` only).
   - Anything destructive goes through `PENDING` + on-screen confirmation (see `supprimer`). Deletion = Recycle Bin only.
2. **Bind it to a permission** in `TOOL_PERM` (existing: `lire`, `ecrire`, `supprimer`, `encyclo`). A new kind of power = a new permission key in `PERMS` (default `false`) and a new checkbox `data-perm="..."` in the drawer **Système → Autorisations** of `index.html`.
3. **Tell R2** in `FILES_RULE` (server.js) when to use it, in one sentence.
4. Update `SKILLS.md` (table) and tick the item in `ROADMAP.md`.
5. Test: `node --check local/server.js`, restart the bridge, ask R2 in the app, check `[tempo]` and `/api/journal`.

Rules: the model never gets a power the user has not ticked; every write/delete is logged in `JOURNAL`; no network access unless a permission says so.
