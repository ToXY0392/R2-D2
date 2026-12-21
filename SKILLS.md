# R2's skills

## The Windows 11 application

| Skill | Permission |
|---|---|
| Talk and listen (click to talk, click to send, live preview; transcribed on the PC), synthesized beeps and French subtitles | — |
| List folders, search by name, read text, PDF, DOCX and XLSX | Read |
| Create folders and text files, move, rename, copy; never overwrites | Change |
| Send to the Recycle Bin, confirmed inside the chat | Recycle Bin |
| Show a list or a sheet in a markdown window, and write it as a new `.md` file | Change for the file |
| Spotify app: play, pause, next, previous, name the track, open a search (the user clicks what to play), through the Windows media controls: no account or web API | Music |
| Journal and undo | — |
| Progress bar in the conversation for long copies and moves, with a stop button | — |
| File explorer in the menu (work in progress): browse drives and sticks, open, copy, move, rename, Recycle Bin, drag and drop | the user’s own clicks |

Daily report, folder watch, ZIP backup and learned habits are coded and tested but not reachable from the window yet. Lore, achievements and the USB announcements exist only in the draft. Plan: [docs/PLAN-windows-app.md](docs/PLAN-windows-app.md).

## The draft

What the **JavaScript draft** can do.
How to teach him a new one: [`.claude/skills/r2-new-skill`](.claude/skills/r2-new-skill/SKILL.md)

## ✅ Operational

| Skill | What it does | Permission |
|---|---|---|
| Talk | Synthesized beeps + word-by-word French subtitles, calm moods | — |
| Listen | Holo headset: continuous listening, each sentence sent after 2.5 s of silence | — |
| Lore | Local French Star Wars Wiki, BM25 search, « Rien dans la base de données » guardrail | `encyclo` |
| Update archives | Weekly incremental update | `encyclo` |
| `lister_lecteurs` | List drives (C:, USB, disks) with free space | `lire` |
| `lister_dossier` | List a folder | `lire` |
| `lire_fichier` | Read a text file | `lire` |
| `chercher` | Find files by name (depth 6, 50 results) | `lire` |
| `creer_dossier` | Create a folder in the allowed folders | `ecrire` |
| `ecrire_fichier` | Write a text file (never overwrites without consent) | `ecrire` |
| `deplacer` | Move / rename | `ecrire` |
| `copier` | Copy a file or folder, never overwrites | `ecrire` |
| `supprimer` | Recycle Bin, confirmed on screen every time | `supprimer` |
| USB watch | Announces drives plugged in / removed | `lire` |
| Mini Explorer | Quick access, drives, preview, open | `lire` |
| Journal | Every action logged | — |
| Achievements | Quiz "The creator" | — |

Tool and permission names are the French identifiers used in `local/server.js`.

## 🛠️ Next

See [ROADMAP.md](ROADMAP.md) and the GitHub Project **R2-D2 Roadmap**: Spotify, the new design, then the file explorer. The installer is built and postponed. Automations and integrations come later.
