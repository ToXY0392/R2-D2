# R2 for Windows 11 — project plan

> Date: 2026-12-21 · Status: steps 0 to 5, the console interface and reliability done ([app/](../app/README.md)). **Step 7, the file explorer, is a work in progress**: first version of 7a, 7b and 7c delivered (7c not yet tried on screen); design and 7d to do. Step 6 (installer, which does not download the small preview model yet) is built and postponed: no other PC to try it on. Ministral 3 14B kept. A new interface is drawn in [the mockup](design/maquette-r2.html), not in the app yet. Next: Spotify, approach to be decided ([roadmap](../ROADMAP.md)).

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
| 3 | Windows 11 window with R2's look, beeps and subtitles; new conversation, confirmation inside the chat, journal, document reading | Done: the owner uses it |
| 4 | Local speech-to-text (click to talk, live preview), microphone settings | Done: the owner confirmed it works |
| 5 | Permissions and first-run screen | Done: an unticked power is neither offered to the model nor executed |
| 6 | Installer ([installer/](../installer/R2.iss)), start with Windows (unticked), model downloads inside R2 | Built and tried on the development PC; still to succeed on a clean PC |
| 7 | A complete file explorer inside R2 ([below](#step-7--the-file-explorer)) | The owner does his everyday file work in it |

## Interface — the console

- One shape everywhere: cut corners, one thin blue line (panels, keys, cards). The next design is in [the mockup](design/maquette-r2.html).
- In the next design the conversation has no bubbles and no background: it rises and fades like the start of a film, R2 on the left, the user on the right. Only copy and deletion questions (and the terminal later) get a card.
- A small card at the top centre holds R2's logic lamps (they follow his voice, in the colour of his mood) and says what he is doing: EN ATTENTE, RÉCEPTION, CALCUL EN COURS, TRANSMISSION. Square at the top, cut corners at the bottom.
- The menu is a drawer sliding from the left; the settings and the file explorer are other pages of it.
- A long copy or move shows a yellow segmented bar in the conversation, without a card; the card shows its percentage.
- A deletion is asked on one line in the text, with two keys under it (the same as the settings); R2 grumbles before he asks.
- R2 starts on his own with a short animation; a click or a key skips it. Windows' "show animations" setting turns the motion off.

## Order from now on

Step numbers are names, not the order.

1. **Reliability.** Done: the application compares the reply with the actions really done (#139); a [bench](bench/README.md) with the owner's real sentences (#117).
2. **Step 7**, the file explorer, in progress: 7a and 7b and 7c (first version), then 7d.
3. Everyday speech, then R2 and Windows.
4. More powers, then automations and memory.
5. **Step 6**, much later: try the installer on a clean PC, then publish it.

## Step 5 — Permissions and first-run screen

One screen in the window, shown at first launch and reachable again from a button:

- Boxes: read files; create, move, rename and copy; Recycle Bin. Only "read" is ticked at first. A "tick all" button ticks the three.
- The microphone settings, on the same screen. A link opens the Windows privacy page if the microphone is blocked.
- Choices are saved with the other settings and can be changed at any time.

## Step 7 — The file explorer

A real explorer in the console style, opened from the menu, working without the model. It reuses the file engine, its journal and its undo. Built in four parts, each usable on its own:

| Part | Content |
|---|---|
| 7a Browse (first version) | Drives and USB sticks, quick access (Desktop, Documents, Downloads, Pictures), folder tree, address bar, back, forward, up; list and icon views, sorting; live refresh when the disk changes |
| 7b Act (first version) | Open with the default program; new folder, copy, cut, paste, rename, move, Recycle Bin, undo; several items at once; drag and drop; context menu; keyboard shortcuts; progress and cancel on long copies |
| 7c Find and see | Search by name, type and date; preview of text, images, PDF, DOCX and XLSX; properties (size, dates, path); hidden items on demand; ZIP: open, extract, compress |
| 7d With R2 | "Ask R2" on a selection ("sort these", "what is in this one?"); R2 shows what he found or changed in the explorer |

Where 7a and 7b stand: the explorer lives in the drawer; hidden and dot items are not shown; a pasted or dropped item with a taken name becomes "name (2)"; drives other than the system one are re-read every 2 s instead of watched, so that a stick can be ejected. Appearance and layout are to be reviewed with the owner.

Rules: nothing is overwritten without asking; deletion goes to the Recycle Bin after confirmation and is refused on drives without one; system folders are read-only. The permission boxes limit what the **model** may do, not the user's own clicks. Network paths stay refused until studied.

## After the first version — more powers, one at a time

Opening programs, running commands, administrator mode (#105). Each one is its own tool with its own box, unticked by default, and a confirmation inside the chat. None is included in "tick all": a misunderstood sentence could then damage Windows, not just a file.

## Later — R2 understands everyday speech

People do not speak in clean commands: slang and swear words, shortcuts ("put that over there"), and several names for the same file or folder ("the invoice", "the EDF thing", "the paper from yesterday"). To build after the first version, in this order:

1. **A bench of real sentences first.** Collect the owner's own wordings, including the ones that failed, and measure before changing anything. Extends #117.
2. **Context.** Remember the last files and folders talked about, so "it", "that one" or "the same place" point to something.
3. **Loose names.** The application matches on part of a name, type, folder and date, and shows the choices when several files fit.
4. **The user's words.** When the user corrects R2 ("by the invoice I mean this file"), R2 offers to remember it. Nothing is learned without a yes; the list stays on the PC and can be read and erased (see #25, #57).
5. **Tone.** Slang and swear words are understood for their meaning. R2 does not repeat them or comment on them.

When in doubt R2 asks, and never acts on a guess for a move or a deletion.

## Later — R2 and Windows, an old couple

Idea from the owner: R2 behaves with Windows the way he behaves with C-3PO in the films: partners who bicker. Windows is the fussy, anxious one; R2 is brave, stubborn and cheeky about it, and still does the job with it.

- Only Windows is teased, never the user: the calm and kind tone towards people stays.
- Short and rare, for instance when Windows refuses an access, asks for a restart or takes too long. Never in place of the useful information, never on a confirmation before deleting.
- No C-3PO voice, lines or imitation: Windows has no voice here; only R2 reacts.

## R2's voice: sound databases to study

Goal: a richer R2 language. **Study first, download only after the owner agrees.**

1. List candidate R2 / droid sound libraries and soundboards: source, author, licence, format, size.
2. For each, answer: may we download it, use it in the app, and redistribute it in a public repository?
3. Sounds taken from the films belong to Lucasfilm. The project rules forbid film audio in the repository, so such packs cannot be shipped.
4. Options to compare: freely licensed droid sounds; a richer synthesizer (more patterns per mood); a sound folder the user fills on their own PC, never distributed (to be checked against the source's terms).

**Decision (2026-12-18): a richer synthesizer.** First pass over the sources found no CC0 droid library; user-fed soundboards (101soundboards, Discord ones) mostly hold film audio with no licence shown, so they are excluded from the repository. The synthesizer needs no licence and keeps R2's own sound identity. Sound folder on the user's PC stays a possible later extra.

## Later — a game launcher

Idea from the owner: something like a gaming launcher inside R2. Scope not decided yet; to settle with him before any work:

- Which games it lists (installed games found on the PC, or a list he builds) and how R2 starts one ("lance Fallout").
- Whether it lives in the drawer, as its own screen, or only by voice.
- It reuses the "opening programs" tool above: unticked by default, with a confirmation in the chat.

## Not in the first version

Automations, Spotify (now next in the roadmap), web use, encyclopedia, quiz, themes. They stay in the roadmap for later.

## Risks

- Qwen 3.5 9B was tested on 10 file sentences only; Granite 4.2 was not tested.
- A rewrite takes longer than a fix; the current app gets only blocking fixes meanwhile.
- WPF has no built-in web speech: voice depends on step 4.
