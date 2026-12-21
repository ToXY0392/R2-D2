<div align="center">

<img src="docs/assets/title.svg" alt="R2-D2 — a local astromech droid for your Windows PC" width="820">

![Windows](https://img.shields.io/badge/Windows-11-6fd8ff?style=for-the-badge&labelColor=0a0d18)
![C#](https://img.shields.io/badge/C%23-.NET%2010-ffe066?style=for-the-badge&labelColor=0a0d18)
![Model](https://img.shields.io/badge/Brain-Ministral%2014B-6fd8ff?style=for-the-badge&labelColor=0a0d18)
![Voice](https://img.shields.io/badge/Voice-Whisper-ff4a3d?style=for-the-badge&labelColor=0a0d18)
![Local](https://img.shields.io/badge/100%25-local-ffe066?style=for-the-badge&labelColor=0a0d18)
![License](https://img.shields.io/badge/License-MIT-6fd8ff?style=for-the-badge&labelColor=0a0d18)

🇬🇧 English · [🇫🇷 Français](README.fr.md)

</div>

**Drive your Windows file system in plain language, with a model that runs on your own PC.**

`C# / .NET 10` · `WPF` · `local LLM with tool calling` · `no cloud, no API key`

*"Copy the invoices folder to my USB stick"* → the model picks the operation → the application resolves the real paths → it acts, and journals it.

| Target design | |
|---|---|
| **Inference** | Ministral 3 14B served locally by LM Studio, under 10 GB |
| **Execution** | The model only chooses tools; paths are resolved by code, never guessed |
| **Safety** | Allowed folders, no silent overwrite, confirmed deletion to the Recycle Bin, undo journal |
| **Interface** | Windows 11 window, voice and keyboard, R2's synthesized beeps |

*Viable base with its console interface. No download yet: see [Try it from the code](#-ignition-sequence--try-it-from-the-code).*

<div align="center"><img src="docs/assets/screens/10-vue-complete.png" alt="R2 next design (mockup): header with the logic lamps, running tasks and mini player, scrolling conversation without bubbles, chat bar" width="820"><br>*The new design, as a mockup: not in the application yet.*</div>

```text
> ASTROMECH ........... ONLINE
> LOGIC CORE .......... Ministral 3 14B (local)
> AUDIO SENSORS ....... Whisper (local)
> OUTSIDE LINK ........ not needed to work
> PROTOCOL ............ nothing overwritten, Recycle Bin on approval
```

<div align="center"><img src="docs/assets/states.svg" alt="R2’s four states" width="820"></div>

<img src="docs/assets/divider.svg" alt="" width="100%">

## ⬢ Capabilities · What R2 does today

A **Windows 11 application in C#** where a small droid **looks after your files**: he finds, reads, copies, moves, renames and, when you agree, throws away. Everything runs on your PC.

- 🗂️ **Files** — list, search, read and summarize (text, PDF, DOCX, XLSX), create, copy, move, rename, zip, Recycle Bin. The application finds the real files from the names you say.
- 🧭 **File explorer (work in progress)** — in the menu: drives and USB sticks, folder tree, list and icons, open, copy, move, rename, Recycle Bin, undo, drag and drop. It works without the model. Its design, search, preview and "Ask R2" are still to come.
- ⚡ **Fast copies** — a folder copy is planned before the first byte (big files first, small ones alternating between folders), then several files are copied at once, as many as the slower disk allows: 1 for a hard disk or a stick, 2 on a network, up to 16 on NVMe. Same-drive moves stay a single rename. 10,000 small files on NVMe: 5.1 s one at a time, 1.9 s now.
- 📊 **Progress** — a long copy or move shows a yellow bar in the conversation, with a button to stop it.
- 🛡️ **Permissions** — on first launch you tick what R2 may do: read, change, Recycle Bin. Only reading is ticked at first. Deleting asks you inside the chat; changes are journaled and can be undone.
- 🎙️ **Voice** — click the microphone, speak, click again to send. Your sentence appears as you say it, transcribed on your PC (in French).
- 🔊 **Still R2** — synthesized beeps, French subtitles, starfield, and a card of small lamps that follows his voice and his mood.
- 📝 **Markdown windows** — a list, a plan or a sheet appears in a window of the conversation, with a COPY key. R2 can also write the `.md` file (never over an existing one). A path or a web link in his answer is clickable: Windows Explorer or your browser opens.
- ⌨️ **Typing** — write on several lines: Enter sends, Shift+Enter starts a new line. The gear at the top right opens the settings.
- 🖥️ **Console interface** — start-up animation, cards with one thin blue line, a sliding menu, and a card that shows what R2 is doing and his mood: waiting, reception, computing, transmission. Replies are laid out in colours (title, numbers, labels). When he asks to throw something away, he grumbles first.

> [!WARNING]
> Once "create, move, rename, copy" is ticked, R2 does it **without asking**. A badly understood sentence can put a file in the wrong place; "Annuler l’action" takes it back.

```mermaid
%%{init: {"theme":"base","themeVariables":{"primaryColor":"#060c18","primaryTextColor":"#6fd8ff","primaryBorderColor":"#6fd8ff","lineColor":"#c99a00"}}}%%
flowchart LR
  A{{"Your voice or keyboard"}} --> B{{"Whisper<br/>transcribes"}} --> C{{"Ministral<br/>picks the tool"}} --> D{{"The application<br/>finds the real paths"}} --> E{{"Your files"}}
  D -.-> F{{"Journal<br/>undo"}}
  classDef gold fill:#060c18,stroke:#ffe066,color:#ffe066,stroke-width:2px
  class C,E gold
```

<img src="docs/assets/divider.svg" alt="" width="100%">

## ⬢ Holo projection · The next design (mockup only)

The interface has been redrawn in an animated mockup. **It is not in the application yet**: the application itself still has the earlier look, and the data shown below is made up.

<div align="center">
<img src="docs/assets/screens/01-accueil.png" alt="Home screen: header with the logic lamps, scrolling conversation without bubbles, single chat bar" width="410">
<img src="docs/assets/screens/02-ecoute.png" alt="Listening: the comlink microphone inside the chat bar" width="410">
<img src="docs/assets/screens/03-musique-spotify.png" alt="Mini music player in the header" width="410">
<img src="docs/assets/screens/04-copies.png" alt="A folder copy inside the conversation" width="410">
<img src="docs/assets/screens/07-taches.png" alt="Running tasks unfolding under the header" width="410">
<img src="docs/assets/screens/08-tiroir-jeux.png" alt="Menu drawer with the games list" width="410">
<img src="docs/assets/screens/09-reglages-comptes.png" alt="Settings window, Accounts tab" width="410">
<img src="docs/assets/screens/12-resume-document.png" alt="A document summed up in a few lines" width="410">
<img src="docs/assets/screens/14-copie-conversation.png" alt="A copy card inside the conversation" width="410">
<img src="docs/assets/screens/15-renommage.png" alt="Renaming many files" width="410">
<img src="docs/assets/screens/17-sauvegarde-zip.png" alt="ZIP backup with four tasks running" width="410">
<img src="docs/assets/screens/18-bilan-du-jour.png" alt="Report of the day" width="410">
<img src="docs/assets/screens/20-fichiers.png" alt="Files window over the conversation" width="410">
</div>

- A conversation that rises and fades like the start of a film, without bubbles: R2 on the left, you on the right. Only copy and deletion questions get a card.
- A header with R2's lamps in the middle, a running-tasks indicator on the left and a mini music player on the right.
- One chat bar, with the microphone on the left and the send arrow on the right.
- A menu drawer: files, mail, music, games, settings.
- Windows that open and move inside R2 (settings with tabs, files, mail).

Download the repository and open [the mockup](docs/design/maquette-r2.html) in a browser (add `#demo` to the address for the scripted scenario), or the [storybook](docs/design/storybook.html) for every component.

<img src="docs/assets/divider.svg" alt="" width="100%">

## ⬢ Ignition sequence · Try it from the code

There is **no download yet**. You need Windows 11 x64, [Git](https://git-scm.com/), the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), and [LM Studio](https://lmstudio.ai/) (open it once) with **Ministral 3 14B Instruct 2512** (about 9.6 GB). The two speech models below are about 550 MB and 60 MB (the small one only shows your sentence while you speak).

```powershell
git clone https://github.com/ToXY0392/R2-D2.git
cd R2-D2
New-Item -ItemType Directory -Force "$env:LOCALAPPDATA\R2\models"
curl.exe -L -o "$env:LOCALAPPDATA\R2\models\ggml-large-v3-turbo-q5_0.bin" https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-large-v3-turbo-q5_0.bin
curl.exe -L -o "$env:LOCALAPPDATA\R2\models\ggml-base-q5_1.bin" https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base-q5_1.bin
dotnet publish app/R2.App -c Release -o "$env:LOCALAPPDATA\R2\app"
& "$env:LOCALAPPDATA\R2\app\R2.exe"
```

`installer\build.ps1` builds a per-user installer, `installer\out\R2-Setup.exe` (needs [Inno Setup 6](https://jrsoftware.org/isinfo.php)). R2 starts LM Studio's server and loads the model itself. These steps have not been tried on a clean PC.

<img src="docs/assets/divider.svg" alt="" width="100%">

## ⬢ Mission log · Where it stands

| Step | Content | State |
|---|---|---|
| 0–2 | Model trial, file engine, model connection | ![DONE](https://img.shields.io/badge/-DONE-6fd8ff?style=flat-square) |
| 3 | Window with R2's look, beeps, document reading | ![DONE](https://img.shields.io/badge/-DONE-6fd8ff?style=flat-square) |
| 4 | Local speech-to-text | ![DONE](https://img.shields.io/badge/-DONE-6fd8ff?style=flat-square) |
| 5 | Permissions and first-run screen | ![DONE](https://img.shields.io/badge/-DONE-6fd8ff?style=flat-square) |
| UI | Console interface | ![DONE](https://img.shields.io/badge/-DONE-6fd8ff?style=flat-square) |
| UI | Home screen design: chat bar, markdown windows, menu and settings as cards (first version, #172) | ![DONE](https://img.shields.io/badge/-DONE-6fd8ff?style=flat-square) |
| — | Reliability: no action claimed that was not done; a bench with real sentences  | ![DONE](https://img.shields.io/badge/-DONE-6fd8ff?style=flat-square) |
| 7 | Faster folder copies: planned first, several files at once (#176) | ![DONE](https://img.shields.io/badge/-DONE-6fd8ff?style=flat-square) |
| 7 | Complete file explorer: browsing and actions work, the rest is to come | ![IN PROGRESS](https://img.shields.io/badge/-IN%20PROGRESS-ffe066?style=flat-square) |
| UI | New design: header, drawer, inner windows, mini player ([mockup](docs/design/maquette-r2.html)) | ![MOCKUP](https://img.shields.io/badge/-MOCKUP%20ONLY-ffe066?style=flat-square) |
| — | Spotify in the application: approach to be decided | ![NEXT](https://img.shields.io/badge/-NEXT-ffe066?style=flat-square) |
| 6 | Installer and model downloads (built; not tried on a clean PC) | ![TO TRY](https://img.shields.io/badge/-TO%20TRY-ffe066?style=flat-square) |

On the last two runs (2026-12-20), 38 then 37 of 40 test sentences succeeded on the real model; 10 of them were used for tuning, 15 are the owner’s own wordings. The 1085-sentence everyday-speech bench passed 776 (2026-12-18). Details: [bench](docs/bench/README.md) · [plan](docs/PLAN-windows-app.md) · [roadmap](ROADMAP.md) · [specifications](SPECIFICATIONS.md) · [app](app/README.md).

<img src="docs/assets/divider.svg" alt="" width="100%">

## ⬢ Archives · The current draft

A Node.js and HTML app using LM Studio with Ministral 3 14B. It gets blocking fixes only. Known limit: it passes 10 out of 10 on the file sentences it was tuned on; other phrasings are not measured.

```powershell
git clone https://github.com/ToXY0392/R2-D2.git
cd R2-D2
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

The installer downloads Node.js, LM Studio, the model (9.6 GB) and a Star Wars encyclopedia. Options: `-SkipEncyclo`, `-SkipModel`, `-WriteRoot "D:\MyFolder"`.

> [!WARNING]
> The draft moves, renames and copies in your user folders, `C:\Dev` and other drives **without asking**. A badly understood request can put a file in the wrong place.

<img src="docs/assets/divider.svg" alt="" width="100%">

## ⬢ Data bank · Docs

[AGENTS.md](AGENTS.md) for AI agents · [SKILLS.md](SKILLS.md) what R2 can do · [sentence bench](docs/bench/README.md) · [STATUS_REPORT.md](STATUS_REPORT.md) current state

**Design** — the look is worked out in [docs/design](docs/design/) before it reaches the app: the [mockup](docs/design/maquette-r2.html), the [storybook](docs/design/storybook.html) and the [palette](docs/design/palette.txt).

**Contributing** — `main` and `dev/integration` are protected: work on a `feat/…` branch, open a pull request, and the CI (`dotnet test app/R2.slnx` for the app, syntax and contract tests for the draft) must be green. Commits follow Conventional Commits. 176 automated tests for the app and 57 for the draft; next steps in the [roadmap](ROADMAP.md).

---

<sub>Unofficial, non-commercial fan project. Star Wars and R2-D2 are trademarks of Lucasfilm Ltd. No Star Wars logos, music, film audio or artwork are included: all sounds are synthesized. The draft downloads content from [Star Wars Wiki FR](https://starwars.fandom.com/fr) (CC BY-SA 3.0).</sub>

<div align="center"><img src="docs/assets/footer.svg" alt="May the Force be with you" width="820"></div>
