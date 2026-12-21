# R2-D2 — Status report

> Date: 2026-12-21 · Repository: https://github.com/ToXY0392/R2-D2 · Read `AGENTS.md` before changing anything.

## Where it stands

Windows 11 application in C# / .NET 10 (WPF), Ministral 3 14B in LM Studio, Whisper for speech: [plan](docs/PLAN-windows-app.md).

- **Done**: steps 0 to 5, reliability, planned parallel folder copies, the interface redesign, Spotify control (Windows media controls, mini player).
- **In progress**: step 7, the file explorer (browse and act delivered; search and preview not verified).
- **Merged, not visible yet**: daily report (#24), folder watch (#15), ZIP backup (#22), explorer selection sent to the model (#143), learned habits (#25).
- **Built, postponed**: installer (step 6); no release is published.
- **Next**: mood stuck on "curieux", explorer, everyday speech.

## Measures

- Tests: 184 for the app (`dotnet test app/R2.slnx`), 57 for the draft (`node --test "local/test/*.test.js"`).
- [File sentence bench](docs/bench/README.md): 38/40 then 37/40 (2026-12-20).
- Everyday-speech bench: 776/1085 (2026-12-18).

## Known limits of the application

- Not tried on screen: explorer column sorting, tree expansion and most keyboard shortcuts.
- Parallel copies are not tried on a stick or a network drive.
- The installer has not succeeded on a clean PC.
- Spotify: a search opens in the app; the user chooses what to play.

## JavaScript draft

Blocking fixes only. `local/server.js` on :8787, opened by `R2.exe` in a Chrome app window; speech recognition needs the browser's online service; the Tauri shell and MSI are not validated (#97).
