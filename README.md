<div align="center">

# R2-D2

### *A local astromech droid for your Windows PC.*

**Beeps. Subtitles. Lore. Files. 100 % offline.**

[![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-0a0d18?style=for-the-badge&logo=windows&logoColor=6fd8ff)](#-hardware)
[![Node.js](https://img.shields.io/badge/Node.js-LTS-0a0d18?style=for-the-badge&logo=nodedotjs&logoColor=ffe066)](https://nodejs.org)
[![LM Studio](https://img.shields.io/badge/LM%20Studio-local%20AI-0a0d18?style=for-the-badge&logoColor=6fd8ff)](https://lmstudio.ai)
[![Model](https://img.shields.io/badge/Ministral%203-14B%20Q5__K__M-0a0d18?style=for-the-badge&logoColor=ffe066)](https://huggingface.co/mistralai/Ministral-3-14B-Instruct-2512-GGUF)
[![Offline](https://img.shields.io/badge/Cloud-none-0a0d18?style=for-the-badge&logoColor=6fd8ff)](#-privacy)
[![License](https://img.shields.io/badge/License-MIT-0a0d18?style=for-the-badge&logoColor=ffe066)](LICENSE)

🇬🇧 English · [🇫🇷 Français](README.fr.md)

</div>

---

> *A long time ago, on a desktop far, far away…*
> A small blue-and-white droid woke up inside a Windows PC. He doesn't speak Basic — he **beeps**.
> Luckily, his translation module prints every word in **yellow subtitles**.

---

## ✦ What R2 does

| | |
|---|---|
| 🔊 **Talks like R2** | Every answer is a stream of synthesized beeps, whistles and razzes (Web Audio, no film audio). The French subtitle appears word by word, synced to the beeps. |
| 🌌 **Knows the galaxy** | A local copy of the French Star Wars Wiki (~35 000 pages) is searched for every question. If it's not in the archives, R2 says *« Rien dans la base de données »* instead of making things up. |
| 🗂️ **Handles your files** | Lists, reads and searches every drive (including USB sticks, announced when plugged in). Writes, moves and renames **only** inside one allowed folder. Deletes **only** to the Recycle Bin, **after you click OK**. |
| 🎙️ **Listens** | Click the mic, speak, R2 answers after 2.5 s of silence. Listening stops by itself after 15 s. |
| 🧠 **Runs at home** | The AI model runs on your GPU through LM Studio. No API key, no subscription, no cloud. |
| 🏆 **Hides secrets** | Achievements, a 10-question quiz… and the name of his creator, written in droid glyphs until you earn it. |

## ✦ Personality

R2 is **loyal, stubborn, brave and mischievous**. Warm and playful with you (you're his friend, not C-3PO), a teaser in small doses, truly cheeky only with the Empire. He never breaks character, never sounds like an assistant, and his mood shows on screen — no stage directions in the subtitles.

## ✦ Hardware

| | Minimum | Recommended (tested) |
|---|---|---|
| OS | Windows 10 64-bit | Windows 11 |
| GPU | any (CPU fallback, slow) | 12–16 GB VRAM — tested on **AMD RX 7900 GRE 16 GB** |
| RAM | 16 GB | 32 GB |
| Disk | 15 GB free | SSD |
| Speed | — | ~16 tokens/s, first word in ~0.4 s |

## ✦ Install — one command

```powershell
git clone https://github.com/ToXY0392/R2-D2.git
cd R2-D2
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

The installer does everything (and can be rerun safely):
Node.js → LM Studio → Ministral 3 14B model (9.6 GB) → write zone → interface → encyclopedia (~20 min) → `R2.exe` + **R2-D2** shortcut on your Desktop and Start menu.

Options: `-WriteRoot "D:\MyFolder"` · `-SkipEncyclo` · `-SkipModel`

> 🤖 **Using an AI agent?** Give it this repo's URL and say *"install it"*. Everything it needs is in [AGENTS.md](AGENTS.md).

## ✦ Use

Double-click **R2-D2**. Tap the pulsing dot to wake him up.

- ⌨️ **Write** — the screen button, or just start typing.
- 🎙️ **Speak** — the mic button.
- 🤖 **Control center** — the R2 icon, top-left:
  **R2** (name, volume, achievements) · **Files** (mini Explorer) · **Chip** (model status, speed, encyclopedia) · **System** (permissions, autostart).

## ✦ Permissions

Nothing happens without a ticked box in **System → Permissions**:

| Permission | Default | What it allows |
|---|---|---|
| Read | ✅ | List, read, search all drives |
| Write | ✅ | Create / write / move — only in the write zone |
| Recycle Bin | ⬜ | Send to Recycle Bin, **confirmed on screen every time** |
| Encyclopedia | ✅ | Weekly read-only update from the wiki |

## ✦ Privacy

Your conversations, files and model stay on your PC. The only network traffic: the one-time model download, and the encyclopedia updates (if allowed).

## ✦ Architecture

```
index.html          the droid: UI, beeps, subtitles, quiz, drawer
local/server.js     the bridge (port 8787): LM Studio streaming, tools, permissions
local/encyclo.js    the archives: wiki download, updates, BM25 search
local/build.js      builds local/index.html from index.html
local/exe/          R2.exe launcher (C#), icon, shortcuts
install.ps1         full installation
```

## ✦ Docs

[CAHIER_DES_CHARGES.md](CAHIER_DES_CHARGES.md) — specifications (FR) · [SKILLS.md](SKILLS.md) — what R2 can do · [ROADMAP.md](ROADMAP.md) — where he's going · [AGENTS.md](AGENTS.md) — for AI agents

## ✦ Branches

`main` stable · `dev/integration` integration · `feat/design` current work

---

<sub>Unofficial, non-commercial fan project. Star Wars and R2-D2 are trademarks of Lucasfilm Ltd. No Star Wars logos, music, film audio or artwork are included — all sounds are synthesized. Encyclopedia content: [Star Wars Wiki FR](https://starwars.fandom.com/fr), CC BY-SA 3.0, downloaded at install time. Model: Ministral 3 by Mistral AI, Apache 2.0.</sub>

<div align="center"><b>May the Force be with you.</b> 🔵⚪</div>
