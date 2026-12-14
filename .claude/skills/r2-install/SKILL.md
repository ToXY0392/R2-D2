---
name: r2-install
description: Install, repair or relaunch the local R2-D2 assistant on Windows (Node, LM Studio, Ministral 14B model, encyclopedia, R2.exe, shortcuts). Use when asked to set up R2 from this repository, when R2 does not start, or after a fresh clone.
---

# Install R2-D2 locally

1. Check the machine: Windows 10/11, ≥ 16 GB RAM, ≥ 15 GB free on C:, a GPU with ≥ 12 GB VRAM recommended (CPU works, slowly).
2. From the repo root run, in PowerShell:
   `powershell -ExecutionPolicy Bypass -File .\install.ps1`
   Options: `-WriteRoot "D:\Folder"` (where R2 may write), `-SkipEncyclo`, `-SkipModel`.
   The script is idempotent: rerun it after any failure.
3. If step 3 stops with "lms.exe introuvable": ask the user to open LM Studio once, then rerun.
4. If `lms ls` does not list `ministral-3-14b-instruct-2512` after download: close and reopen LM Studio (it only indexes manually placed files on start), then rerun.
5. Launch: desktop shortcut **R2-D2**, or `.\local\lancer-r2.ps1`.
6. Verify: `curl http://localhost:8787/api/status` returns `"lmstudio":true,"loaded":true`.

Never type the user's passwords or tokens. Never weaken the permission model in `local/server.js`.
