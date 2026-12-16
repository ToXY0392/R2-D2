# Audit — which language for R2?

> Date: 2026-12-16 · Scope: the desktop file manager (see [ROADMAP.md](../ROADMAP.md))

## Recommendation

**Keep the current stack: JavaScript (Node.js) for the logic, HTML for the interface, Rust only for the thin window shell (Tauri), which already exists. Do not rewrite in Rust now.**

## Update, 2026-12-16

The owner treats the current app as a draft and wants a stable Windows 11 application. With that goal the rewrite is justified: **C# / .NET 10** is chosen ([plan](PLAN-windows-app.md)). The analysis below still holds for fixing the draft.

## What was measured

| Item | Value |
|---|---|
| Bridge (`local/server.js`, `encyclo.js`, `docs.js`) | about 750 lines |
| Interface (`index.html`) | about 1,100 lines |
| Native shell (`native/src/main.rs`) | about 530 lines of Rust |
| Bridge process memory, encyclopedia loaded | about 345 MB |
| `node_modules` (document readers) | 84 MB |
| Model (Ministral 3 14B Q5_K_M) | 9.6 GB |
| Model speed | about 15 tokens/s, first word in about 0.6 s |
| File sentence bench | 7/10 |

The bridge's own latency was **not** measured separately.

## Where the problems come from

The open failures are guessed paths and announced actions that never run. Both come from the model and the instructions it gets. A language change fixes neither.

## Options compared

| Option | Gains | Costs |
|---|---|---|
| **Node.js (current)** | Works, 55+ tests, fast to change | Needs Node (or a bundled runtime); memory higher than a native service |
| TypeScript | Catches type mistakes, same runtime | A build step; can be adopted file by file, or as JSDoc type checking |
| Rust | Single small executable, low memory, strict safety | Full rewrite of the bridge, document readers and tests; slower iteration |
| C# (.NET) | Good Windows integration (Recycle Bin, notifications, scheduled tasks) | Full rewrite; second UI bridge to maintain next to Tauri |
| Python | Rich AI ecosystem | Full rewrite; harder to package; no gain while LM Studio runs the model |

The costs and gains of the options that were not built are engineering judgement, not measurements.

## Is Rust the best?

It is a good choice for the **final packaging** of a Windows app: small window, tray, global shortcut, updates. That is what the Tauri shell does. It is not the best choice for the part that changes every day (tools, prompts, model handling).

## When to reconsider

Rewrite a piece in Rust, behind the same HTTP contract, only if one of these happens:
1. The bridge's memory or start time becomes a real problem on target PCs.
2. Users must install R2 without Node.js and bundling it is not acceptable.
3. The file tools are stable and tested, so a port can be checked against the same tests.

## Related findings

- The MSI expects `node` on the user's PATH (`native/src/main.rs`): for a general public release, bundle a Node runtime with the installer. This is cheaper than a rewrite.
- The updater public key in `native/tauri.conf.json` is empty: updates cannot work until it is set.
