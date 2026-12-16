<div align="center">

<img src="docs/assets/title.svg" alt="R2-D2 — a local astromech droid for your Windows PC" width="640">

![Windows](https://img.shields.io/badge/Windows%2011-0a0d18?style=for-the-badge&logoColor=6fd8ff)
![CSharp](https://img.shields.io/badge/C%23-.NET%2010-0a0d18?style=for-the-badge&logoColor=ffe066)
![Model](https://img.shields.io/badge/Ministral%203-14B-0a0d18?style=for-the-badge&logoColor=6fd8ff)
![Status](https://img.shields.io/badge/status-in%20development-0a0d18?style=for-the-badge&logoColor=ffe066)
![License](https://img.shields.io/badge/License-MIT-0a0d18?style=for-the-badge&logoColor=ffe066)

🇬🇧 English · [🇫🇷 Français](README.fr.md)

</div>

---

**Drive your Windows file system in plain language, with a model that runs on your own PC.**

`C# / .NET 10` · `WPF` · `local LLM with tool calling` · `no cloud, no API key`

*"Copy the invoices folder to my USB stick"* → the model picks the operation → the application resolves the real paths → it acts, and journals it.

| Target design | |
|---|---|
| **Inference** | Ministral 3 14B served locally by LM Studio, under 10 GB |
| **Execution** | The model only chooses tools; paths are resolved by code, never guessed |
| **Safety** | Allowed folders, no silent overwrite, confirmed deletion to the Recycle Bin, undo journal |
| **Interface** | Windows 11 window, voice and keyboard, R2's synthesized beeps |

*In development. A working JavaScript draft is in this repository.*

---

## ✦ What R2 is becoming

A **Windows 11 application in C#** where a small droid **manages your files**: you ask, he copies, moves, renames and recycles. Everything runs on your PC.

> **Status: started.** The file engine exists ([app/](app/README.md)); the model connection works in a console; there is no window yet. The repository also holds a working [draft](#-the-current-draft) in JavaScript.

- 🗂️ **Files** — the model understands you; the application finds the real files and acts. Deleting goes to the Recycle Bin after your OK, and changes are journaled.
- 🔊 **Still R2** — synthesized beeps, French subtitles, yellow and holo blue, calm behaviour.
- 🔒 **Local** — no account, no API key; model file under 10 GB.

## ✦ Where it stands

| Step | Content |
|---|---|
| 0 | Model trial: Ministral 3 14B kept |
| 1 | C# file engine with journal and undo |
| 2 | Model connection: at least 9 sentences out of 10 |
| 3 | Windows 11 window with R2's look and beeps |
| 4 | Local speech-to-text |
| 5 | Installer for a clean PC |

Steps 1 and 2 are done. Details: [plan](docs/PLAN-windows-app.md) · [roadmap](ROADMAP.md) · [specifications](SPECIFICATIONS.md).

## ✦ The current draft

A Node.js and HTML app using LM Studio with Ministral 3 14B. It gets blocking fixes only. Known limit: it passes 10 out of 10 on the file sentences it was tuned on; other phrasings are not measured.

```powershell
git clone https://github.com/ToXY0392/R2-D2.git
cd R2-D2
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

The installer downloads Node.js, LM Studio, the model (9.6 GB) and a Star Wars encyclopedia. Options: `-SkipEncyclo`, `-SkipModel`, `-WriteRoot "D:\MyFolder"`.

⚠️ The draft moves, renames and copies in your user folders, `C:\Dev` and other drives **without asking**. A badly understood request can put a file in the wrong place.

## ✦ Docs

[AGENTS.md](AGENTS.md) for AI agents · [SKILLS.md](SKILLS.md) what the draft can do · [STATUS_REPORT.md](STATUS_REPORT.md) current state

---

<sub>Unofficial, non-commercial fan project. Star Wars and R2-D2 are trademarks of Lucasfilm Ltd. No Star Wars logos, music, film audio or artwork are included: all sounds are synthesized. The draft downloads content from [Star Wars Wiki FR](https://starwars.fandom.com/fr) (CC BY-SA 3.0).</sub>

<div align="center"><b>May the Force be with you.</b> 🔵⚪</div>
