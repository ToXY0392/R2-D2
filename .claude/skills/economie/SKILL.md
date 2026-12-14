---
name: economie
description: Keeps Claude Code sessions cheap on any project - model routing (Sonnet default, Haiku for lookups, Opus only on request), targeted reads instead of repo-wide scans, targeted tests, /compact or /clear between tasks. Use when starting a task or when the context is getting large.
---

# Économie de quotas

## Routage modèle

| Tâche | Modèle |
|-------|--------|
| Défaut (code, debug, édition) | **Sonnet** |
| Recherche simple, lecture, grep, résumé de fichier | **Haiku** (subagent `Explore` / `model: "haiku"`) |
| Architecture complexe, raisonnement lourd | **Opus — uniquement sur demande explicite** |

Changer de modèle : `/model sonnet`. Ne pas lancer de subagent Opus de sa propre initiative.

## Lecture ciblée

- Interdit : `find .` / `ls -R` / Grep sans `path` sur toute la racine. Exclure le bruit : `node_modules/`, `build/`, `dist/`, `.venv/`, `.gradle*/`, `.idea/`, `.git/`.
- Cibler : `path` = dossier concerné (`src/…`), `glob` = extension utile (`*.js`, `*.kt`…).
- Lire avec `offset`/`limit` quand la zone est connue. Ne pas relire un fichier déjà lu.
- Ne pas lire artefacts de build, binaires, lockfiles, logs complets ; filtrer (`tail`, `grep`, `Select-String`).
- Tests : lancer le test ciblé du fichier/module modifié, jamais la suite complète en itération.

## Contexte

- Fin de tâche → mettre à jour `.claude/SESSION_MEMORY.md` (skill `memoire-projet`), puis suggérer `/clear`.
- Même tâche mais contexte long → suggérer `/compact`.
- Sorties d'outils volumineuses → résumer, ne pas recopier.
