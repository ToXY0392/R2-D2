<div align="center">

<img src="docs/assets/title.svg" alt="R2-D2" width="820">

🇬🇧 English · [🇫🇷 Français](README.fr.md)

</div>

**A local voice and text assistant that manages files on a Windows 11 PC.** The language model and speech recognition run on the machine: no cloud service, no API key.

<div align="center"><img src="docs/assets/carousel.svg" alt="Three views of the interface mockup: home screen, conversation and menu drawer" width="860"><br><sub>Interface mockup with sample data. The application follows this design.</sub></div>

<img src="docs/assets/divider.svg" alt="" width="100%">

## What the application does

| Area | Details |
|---|---|
| Files | List, search, read and summarize (text, PDF, DOCX, XLSX), create, copy, move, rename, zip, send to the Recycle Bin |
| Safety | Allowed folders, permissions per action, no silent overwrite, confirmation before deletion, undo journal |
| Voice | Click the microphone, speak, click again to send; transcription on the PC (French) |
| Music | Play, pause, next, previous and search in the Spotify app, through the Windows media controls; no account or web API |
| Interface | Conversation without bubbles, mini player, running tasks, menu drawer, windows inside the app; the player and task cards can be moved |

A search opens in Spotify and you choose what to play. Once "create, move, rename, copy" is ticked, these actions run without asking; "Annuler l’action" reverts them.

```mermaid
flowchart LR
  A[Voice or keyboard] --> B[Whisper] --> C[Ministral 3 14B chooses a tool] --> D[The application resolves real paths] --> E[Files]
  D -.-> F[Undo journal]
```

## Run it from the code

No download is published. Requirements: Windows 11 x64, [Git](https://git-scm.com/), [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), [LM Studio](https://lmstudio.ai/) (opened once) with **Ministral 3 14B Instruct 2512** (about 9.6 GB). The two speech models are about 550 MB and 60 MB.

```powershell
git clone https://github.com/ToXY0392/R2-D2.git
cd R2-D2
New-Item -ItemType Directory -Force "$env:LOCALAPPDATA\R2\models"
curl.exe -L -o "$env:LOCALAPPDATA\R2\models\ggml-large-v3-turbo-q5_0.bin" https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-large-v3-turbo-q5_0.bin
curl.exe -L -o "$env:LOCALAPPDATA\R2\models\ggml-base-q5_1.bin" https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base-q5_1.bin
dotnet publish app/R2.App -c Release -o "$env:LOCALAPPDATA\R2\app"
& "$env:LOCALAPPDATA\R2\app\R2.exe"
```

`installer\build.ps1` builds a per-user installer (needs [Inno Setup 6](https://jrsoftware.org/isinfo.php)). These steps have not been tried on a clean PC.

<img src="docs/assets/divider.svg" alt="" width="100%">

## Status

| Item | State |
|---|---|
| File operations, journal, permissions, voice | Done |
| Interface redesign | Done |
| Spotify control | Done |
| File explorer | In progress: browsing and actions work; search and preview are not verified |
| Installer | Built, not tried on a clean PC |
| Mail, games | Not started (shown as unavailable) |

Details: [roadmap](ROADMAP.md) · [plan](docs/PLAN-windows-app.md) · [specifications](SPECIFICATIONS.md) · [application](app/README.md) · [sentence bench](docs/bench/README.md).

## Design and contributing

The design is worked out in [docs/design](docs/design/) ([mockup](docs/design/maquette-r2.html), [storybook](docs/design/storybook.html), [palette](docs/design/palette.txt)). `main` and `dev/integration` are protected: work on a branch and open a pull request. 184 automated tests for the application, 57 for the earlier JavaScript draft ([AGENTS.md](AGENTS.md)).

---

<sub>Unofficial, non-commercial fan project. Star Wars and R2-D2 are trademarks of Lucasfilm Ltd. No Star Wars logos, music, film audio or artwork are included; sounds are synthesized.</sub>
