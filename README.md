<div align="center">

<img src="docs/assets/title.svg" alt="R2-D2 — a local astromech droid for your Windows PC" width="640">

[![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-0a0d18?style=for-the-badge&logo=windows&logoColor=6fd8ff)](#-episode-iv--the-hardware)
[![Node.js](https://img.shields.io/badge/Node.js-LTS-0a0d18?style=for-the-badge&logo=nodedotjs&logoColor=ffe066)](https://nodejs.org)
[![LM Studio](https://img.shields.io/badge/LM%20Studio-local%20AI-0a0d18?style=for-the-badge&logoColor=6fd8ff)](https://lmstudio.ai)
[![Model](https://img.shields.io/badge/Ministral%203-14B%20Q5__K__M-0a0d18?style=for-the-badge&logoColor=ffe066)](https://huggingface.co/mistralai/Ministral-3-14B-Instruct-2512-GGUF)
[![Tests](https://img.shields.io/github/actions/workflow/status/ToXY0392/R2-D2/test.yml?branch=main&style=for-the-badge&label=tests&labelColor=0a0d18&color=1d4fa3)](https://github.com/ToXY0392/R2-D2/actions/workflows/test.yml)
[![Cloud](https://img.shields.io/badge/Cloud-none-0a0d18?style=for-the-badge&logoColor=6fd8ff)](#-episode-vii--privacy)
[![License](https://img.shields.io/badge/License-MIT-0a0d18?style=for-the-badge&logoColor=ffe066)](LICENSE)

🇬🇧 English · [🇫🇷 Français](README.fr.md)

</div>

---

<div align="center">

*Not so long ago, on a desktop very, very close…*

**A small blue-and-white droid woke up inside a Windows PC.**<br>
He doesn't speak Basic: he **beeps**.<br>
Luckily, his translation module prints every word in **yellow subtitles**.

</div>

---

## ✦ Episode I — What R2 does

| | |
|---|---|
| 🔊 **Talks like R2** | Every answer is a stream of synthesized beeps, whistles and razzes (Web Audio, no film audio). The French subtitle appears word by word, synced to the beeps. |
| 🌌 **Knows the galaxy** | A local copy of the French Star Wars Wiki (~35 000 pages), searched for every question, with a VF/VO alias table (*Darth Vader* = *Dark Vador*). If it's not in the archives, R2 says *« Rien dans la base de données »* instead of making things up. |
| 🗂️ **Handles your files** | Lists, reads and searches every drive (USB sticks announced when plugged in). Reads **PDF, Word and Excel**. Finds duplicates. Writes **only** inside one allowed folder; deletes **only** to the Recycle Bin, **after you click OK**. |
| 🛰️ **Watches the PC** | CPU, memory and disks in the Chip tab. Windows notifications signed R2. |
| 🎙️ **Listens** | Click the headset, speak; each sentence is sent after a pause, and listening stays on until you click again. |
| 🧠 **Remembers** | Your conversation survives a reload. |
| 🔁 **Never stays down** | If LM Studio stops, R2 restarts it and answers anyway. |
| 🏆 **Hides secrets** | Achievements, a reflex mini-game, a 10-question quiz… and the name of his creator, written in droid glyphs until you earn it. |

## ✦ Episode II — Personality

R2 is **loyal, stubborn, brave and mischievous**. Warm and playful with you (you're his friend, not a protocol droid), a teaser in small doses, truly cheeky only with the Empire. He never breaks character, never sounds like an assistant, and his mood shows on screen, with no stage directions in the subtitles.

## ✦ Episode III — Install, one command

```powershell
git clone https://github.com/ToXY0392/R2-D2.git
cd R2-D2
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

The installer does everything (and can be rerun safely):
Node.js → LM Studio → Ministral 3 14B model (9.6 GB) → write zone → document readers → interface → encyclopedia (~20 min) → `R2.exe` + **R2-D2** shortcut on your Desktop and Start menu.

Options: `-WriteRoot "D:\MyFolder"` · `-SkipEncyclo` · `-SkipModel`

> 🤖 **Using an AI agent?** Give it this repo's URL and say *"install it"*. Everything it needs is in [AGENTS.md](AGENTS.md).

## ✦ Episode IV — The hardware

| | Minimum | Recommended (tested) |
|---|---|---|
| OS | Windows 10 64-bit | Windows 11 |
| GPU | any (CPU fallback, slow) | 12–16 GB VRAM, tested on **AMD RX 7900 GRE 16 GB** |
| RAM | 16 GB | 32 GB |
| Disk | 15 GB free | SSD |
| Speed | — | ~16 tokens/s, first word in ~0.4 s |

## ✦ Episode V — Use

Double-click **R2-D2**. Tap the pulsing dot to wake him up.

- ⌨️ **Write**: the screen button.
- 🎙️ **Speak**: the holo headset button.
- 🤖 **Control center**: the R2 icon, top-left.
  **R2** (name, volume, achievements, mini-game) · **Files** (mini Explorer) · **Chip** (model, speed, PC health, encyclopedia) · **System** (permissions, rules, language, autostart).
- 🇬🇧 The interface is French by default; switch to English in **System**.

## ✦ Episode VI — Permissions

Nothing happens without a ticked box in **System → Permissions**:

| Permission | Default | What it allows |
|---|---|---|
| Read | ✅ | List, read, search all drives; read documents; find duplicates |
| Write | ✅ | Create / write / move in your user folders, `C:\Dev` and other drives |
| Recycle Bin | ⬜ | Send to Recycle Bin (confirmed on screen every time) |
| Restart AI | ✅ | Restart LM Studio when it stops |
| Notifications | ✅ | Show Windows notifications |
| Encyclopedia | ✅ | Weekly read-only update from the wiki |

## ✦ Episode VII — Privacy

Your conversations, files and model stay on your PC. The only network traffic: the one-time downloads at install, and the encyclopedia updates (if allowed).

## ✦ Episode VIII — Inside the droid

```
index.html          the droid: UI, beeps, subtitles, quiz, drawer
local/server.js     the bridge (port 8787): LM Studio streaming, tools, permissions, watchdog
local/encyclo.js    the archives: wiki download, updates, BM25 search + alias.json
local/docs.js       document readers (PDF, Word, Excel) in an isolated process
local/test/         contract tests, run on Windows by GitHub Actions
local/exe/          R2.exe launcher (C#), icon, shortcuts
install.ps1         full installation
```

Next stop: a native Rust shell (Tauri) replacing `R2.exe`, then a Rust core behind the same tested contract. See the [roadmap](ROADMAP.md).

## ✦ Episode IX — Docs and branches

[SPECIFICATIONS.md](SPECIFICATIONS.md) specifications · [SKILLS.md](SKILLS.md) what R2 can do · [ROADMAP.md](ROADMAP.md) where he's going · [AGENTS.md](AGENTS.md) for AI agents · [docs/COPILOT_QUEUE.md](docs/COPILOT_QUEUE.md) tasks for GitHub Copilot

`main` stable · `dev/integration` integration · `feat/*` work in progress. `main` and `dev/integration` only change through a pull request with green tests.

---

<sub>Unofficial, non-commercial fan project. Star Wars and R2-D2 are trademarks of Lucasfilm Ltd. No Star Wars logos, music, film audio or artwork are included: all sounds are synthesized. Encyclopedia content: [Star Wars Wiki FR](https://starwars.fandom.com/fr), CC BY-SA 3.0, downloaded at install time. Model: Ministral 3 by Mistral AI, Apache 2.0.</sub>

<div align="center"><b>May the Force be with you.</b> 🔵⚪</div>
