# R2's skills

What the **current draft** can do. The Windows 11 rewrite ([plan](docs/PLAN-windows-app.md)) brings the file skills first.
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

See [ROADMAP.md](ROADMAP.md) and the GitHub Project **R2-D2 Roadmap**: first the C# file engine (with undo), then reliable tool calls, the Windows 11 window, local voice and the installer. Automations and integrations come later.
