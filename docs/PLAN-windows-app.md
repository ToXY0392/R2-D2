# R2 for Windows 11 — project plan

> Date: 2026-12-16 · Status: steps 1 and 2 done ([app/](../app/README.md)); no window yet. Step 0 done: Ministral 3 14B kept.

## Goal

A stable Windows 11 application: R2 manages your files. The current JavaScript app is a draft and stays usable until the new one does at least as well.

## Decisions

| Topic | Choice |
|---|---|
| Language | C# on .NET 10 (long-term support) |
| Interface | WPF with the Windows 11 style |
| Model | Ministral 3 14B (9.6 GB), in LM Studio at first. Model file under 10 GB |
| R2 | Keep the look (yellow and holo blue, waveform, droid glyphs), the synthesized beeps, the subtitles and the calm behaviour |

## Design rule

**The model understands the request; the application finds the files and acts.** Names are resolved to real paths by code, and R2 asks only when several files match. Deletion goes to the Recycle Bin after confirmation. Confirmations (deletion to the Recycle Bin) appear in the chat, after the last message, with their buttons; no separate popup window. Every change is journaled and can be undone when Windows allows it. Text read from a file or the web is data, never an instruction.

## Steps

| Step | Content | Done when |
|---|---|---|
| 0 | Try Qwen on the current app | Done: Ministral 20/20, Qwen 3.5 9B 19/20 on the file sentence bench. Ministral kept |
| 1 | C# file engine, no AI: list, search, copy, move, rename, recycle, journal, undo, allowed folders | All tests pass, including the path safety cases of the current app |
| 2 | Model connection and tool calls | Done: 24/25 on each of three runs (console). PDF, DOCX and XLSX reading not ported yet |
| 3 | Windows 11 window with R2's look, beeps and subtitles; new conversation, confirmation inside the chat, journal | Daily use without blocking |
| 4 | Local speech-to-text | The microphone works offline |
| 5 | Installer | Full install succeeds on a clean PC |

## R2's voice: sound databases to study

Goal: a richer R2 language. **Study first, download only after the owner agrees.**

1. List candidate R2 / droid sound libraries and soundboards: source, author, licence, format, size.
2. For each, answer: may we download it, use it in the app, and redistribute it in a public repository?
3. Sounds taken from the films belong to Lucasfilm. The project rules forbid film audio in the repository, so such packs cannot be shipped.
4. Options to compare: freely licensed droid sounds; a richer synthesizer (more patterns per mood); a sound folder the user fills on their own PC, never distributed (to be checked against the source's terms).

## Not in the first version

Automations, Spotify, web use, encyclopedia, quiz, themes. They stay in the roadmap for later.

## Risks

- Qwen 3.5 9B was tested on 10 file sentences only; Granite 4.2 was not tested.
- A rewrite takes longer than a fix; the current app gets only blocking fixes meanwhile.
- WPF has no built-in web speech: voice depends on step 4.
