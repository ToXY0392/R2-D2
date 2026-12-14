---
name: revue-et-git
description: Pre-commit review for any project - checks the diff, runs tests of the touched files, updates TODO.md if present and drafts a Conventional Commits message. Use when about to commit or push.
---

# Revue et Git

## 1. Diff

```bash
git status --short
git diff --stat
git diff
```

Vérifier :
- seuls les fichiers attendus sont modifiés (sinon signaler) ;
- aucun secret (`.env`, tokens, clés, `local.properties`, `credentials*`) ;
- pas de code mort, `console.log`/`println` de debug, `TODO` ajouté sans raison ;
- branche ≠ branche par défaut (`main`) sinon proposer `{feat|fix|docs|test|chore}/<slug>`.

## 2. Tests des fichiers touchés

Déduire depuis `git diff --name-only`, puis lancer les tests ciblés du projet (`npm test`, `node --test <fichier>`, `pytest`, `gradlew :<module>:test`…). Lint si configuré (`npm run lint`).
Rapporter le résultat réel. Rouge → pas de commit.

## 3. TODO.md

S'il existe : cocher les items faits, ajouter les suites découvertes. Sinon ne pas le créer.
Mettre à jour `.claude/SESSION_MEMORY.md` (skill `memoire-projet`).

## 4. Message de commit

Conventional Commits, impératif, ≤ 72 car. :

```
<type>(<scope>): <résumé>

<pourquoi, 1-3 lignes>
```

Types : `feat` `fix` `docs` `test` `chore` `refactor`. Scope = module/dossier touché.

## 5. Push

Commit et push **uniquement sur demande explicite**. Jamais `--force` ni `--no-verify`.
