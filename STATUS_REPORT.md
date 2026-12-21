# R2-D2 — Status report

> Date: 2026-12-21 · Repository: https://github.com/ToXY0392/R2-D2 · Read `AGENTS.md` before changing anything.

## Where it stands

Windows 11 application in C# / .NET 10 (WPF), Ministral 3 14B in LM Studio, Whisper for speech: [plan](docs/PLAN-windows-app.md).

- **Done**: steps 0 to 5, the console interface, reliability (no action announced that was not done), planned parallel folder copies.
- **In progress**: step 7, the file explorer (browse and act delivered; search and preview not tried on screen).
- **Merged, not visible yet**: daily report (#24), folder watch (#15), ZIP backup (#22), explorer selection sent to the model (#143), learned habits (#25).
- **Mockup only**: the new interface, with a 20-step simulated scenario and a conversation without bubbles ([mockup](docs/design/maquette-r2.html), [storybook](docs/design/storybook.html)).
- **Built, postponed**: installer (step 6), no other PC to try it on; no release is published.
- **Next**: Spotify, approach to be decided (Spotify's developer policy forbids voice control by an assistant).

## Measures

- Tests: 176 for the app (`dotnet test app/R2.slnx`), 57 for the draft (`node --test "local/test/*.test.js"`).
- [File sentence bench](docs/bench/README.md): 38/40 then 37/40 (2026-12-20).
- Everyday-speech bench: 776/1085 (2026-12-18).

## Known limits of the application

- Not tried on screen: explorer column sorting, tree expansion and most keyboard shortcuts.
- A move to another drive is only checked by tests; on a slow USB stick, stopping a copy can take a minute.
- Parallel copies are not tried on a stick or a network drive.
- The installer has not succeeded on a clean PC.

## JavaScript draft

Blocking fixes only. `local/server.js` on :8787, opened by `R2.exe` in a Chrome app window; speech recognition needs the browser's online service; the Tauri shell and MSI are not validated (#97).
