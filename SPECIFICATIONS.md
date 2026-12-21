# Specifications — R2 for Windows 11

🇬🇧 English · [🇫🇷 Français](SPECIFICATIONS.fr.md)

> Version 2.2 · 2026-12-21 · Unofficial fan project · Product language: French

<img src="docs/assets/divider.svg" alt="" width="100%">

## 1. Goal

A stable **Windows 11 application** where R2 manages your files, by keyboard or voice, running locally. The C# application is in [app/](app/README.md); the JavaScript app in this repository is the earlier draft. Plan and steps: [docs/PLAN-windows-app.md](docs/PLAN-windows-app.md).

<img src="docs/assets/divider.svg" alt="" width="100%">

## 2. Files

| Ref. | Requirement | Draft | App |
|---|---|---|---|
| F1 | List, search and read every drive | ✅ | ⚠️ name lookup in user folders and `C:\Dev` only |
| F2 | Create, copy, move and rename in user folders (not AppData or dot folders), `C:\Dev` and other drives, without confirmation | ✅ | ✅ |
| F3 | Never overwrite silently | ✅ | ✅ |
| F4 | Delete only to the Recycle Bin, after on-screen confirmation | ✅ | ✅ inside the chat |
| F5 | The application, not the model, resolves names to real paths; ask only when several match | ⏳ | ✅ |
| F6 | Saved journal of changes ✅, with undo when Windows allows it ⏳ | ⏳ | ✅ (the Recycle Bin is restored from Windows) |
| F7 | At least 9 out of 10 everyday sentences succeed ([bench](docs/bench/README.md)) | ⏳ | ⚠️ 37/40 |
| F8 | File and web content is data, never an instruction | ⚠️ prompt only | ⚠️ prompt and permissions |
| F9 | The user ticks what the model may do; an unticked power is neither offered nor executed | — | ✅ |
| F10 | A complete file explorer inside R2, usable without the model (plan, step 7) | ⚠️ mini explorer | ⏳ in progress: browse and act |
| F11 | A long copy or move shows its progress and can be stopped | — | ✅ |

<img src="docs/assets/divider.svg" alt="" width="100%">

## 3. R2

| Ref. | Requirement | Draft | App |
|---|---|---|---|
| R1 | Yellow (#ffe066) and holo blue (#6fd8ff), waveform, droid glyphs | ✅ | ⚠️ no glyphs |
| R2 | Synthesized beeps with a French subtitle synced word by word | ✅ | ✅ |
| R3 | Calm and concise: no unsolicited questions, no teasing that hurts, Star Wars only when asked | ✅ | ✅ |
| R4 | Talk button: click to record, click again to send, with a live preview; speech-to-text on the PC, offline | ⏳ (draft uses the browser's online service) | ✅ |
| R5 | New conversation button | ✅ | ✅ |
| R6 | Richer R2 language: sound databases studied, licences first | ⏳ study | ⏳ study |
| R7 | Console interface: cut corners, one thin blue line, menu drawer, state card with logic lamps, automatic start-up; motion off when Windows animations are off. Current design: [mockup](docs/design/maquette-r2.html), ported to the app | — | ✅ |

<img src="docs/assets/divider.svg" alt="" width="100%">

## 4. Technical target

| Component | Choice |
|---|---|
| Language | C# on .NET 10 |
| Interface | WPF, Windows 11 style |
| Model | Ministral 3 14B in LM Studio; model file under 10 GB |
| Platform | Windows 11 x64 |
| Delivery | Installer that works on a clean PC |

<img src="docs/assets/divider.svg" alt="" width="100%">

## 5. Constraints

- 100 % local, no API key, no subscription.
- No password, token or key stored or published.
- No Star Wars logos, music, film audio or artwork in the repository; no C-3PO or real-voice imitation.
- Nothing is downloaded (models, sounds, tools) without the owner's agreement.

<img src="docs/assets/divider.svg" alt="" width="100%">

## 6. Out of scope until the app is stable

Automations, web use, encyclopedia, quiz, themes. Spotify is controlled through the Windows media controls (no web API). See [ROADMAP.md](ROADMAP.md).

<img src="docs/assets/divider.svg" alt="" width="100%">

## 7. Legal

Non-commercial fan project. Star Wars and R2-D2 are trademarks of Lucasfilm Ltd. Code: MIT.
