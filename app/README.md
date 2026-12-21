# R2 for Windows 11 (C#)

Steps 1 to 6 of the [plan](../docs/PLAN-windows-app.md) (file engine, model connection, window, local speech, permissions, installer) and step 7, the file explorer, in progress. The installer has not been tried on a clean PC.

| Project | Content |
|---|---|
| `R2.Core` | `FileEngine` (list, search, create folder, copy, move/rename, recycle, undo), `Operation` (progress and stop of long copies), `Browser` (explorer navigation), `PathGuard` (allowed folders), `Journal`, Windows Recycle Bin; `NameResolver` (real paths from names), `DocumentReader` (PDF with [PdfPig](https://github.com/UglyToad/PdfPig), Apache-2.0; DOCX and XLSX), `FileTools` and `ModelClient` (tool calls), `SpotifyMusic` (Windows media controls, no web API). Coded and tested, not used by the window yet: `DailyReport`, `FolderSort`, `Backup`, `Habits`, `SelectionContext` |
| `R2.App` | The window: chat, confirmation inside the chat, journal, undo, new conversation, permission boxes and microphone settings on first launch, model start, click-to-talk with a live preview and local transcription (Whisper, models in `%LOCALAPPDATA%\\R2\\models`), with the start-up animation, the console card and its holographic wave, the menu drawer with the settings, synthesized beeps and word-by-word subtitles; the file explorer in the drawer (`ExplorerPage`, work in progress) and the progress bar of long copies (`OperationLine`) |
| `R2.Cli` | Talk to R2 in a console, or run the sentence bench |
| `R2.Core.Tests` | xUnit tests in a temporary folder, with a fake Recycle Bin (`R2_REAL_BIN=1` also tries the real one) |

```powershell
dotnet test app/R2.slnx
dotnet run --project app/R2.App            # the window; needs LM Studio with the model loaded
dotnet run --project app/R2.Cli            # needs LM Studio with the model loaded
dotnet run --project app/R2.Cli -- bench   # works only inside essais/Bureau; results kept in docs/bench
dotnet publish app/R2.App -c Release -o "$env:LOCALAPPDATA\R2\app"   # a copy outside the repository
powershell -ExecutionPolicy Bypass -File installer\build.ps1        # installer\out\R2-Setup.exe (needs Inno Setup 6)
```

Rules: nothing is overwritten (the explorer adds "(2)" to a taken name); deletion goes to the Recycle Bin after confirmation and is refused on drives without one; recycled items are restored from Windows, not by `Undo`.
