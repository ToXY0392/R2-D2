---
name: plan-et-execution
description: Two-phase workflow for any project - a short 3-5 point plan validated by the user before any edit, then incremental execution checked by targeted tests. Use when starting any non-trivial feature, fix or refactor.
---

# Plan puis exécution

## Phase 1 — Plan (aucune édition)

1. Lire uniquement le code concerné (voir skill `economie`).
2. Produire un plan **3 à 5 points** max :
   - objectif en 1 ligne
   - fichiers touchés (chemins exacts)
   - étapes numérotées
   - test(s) ciblé(s) qui prouveront le résultat
   - risques / inconnues
3. **STOP. Attendre validation explicite.** Pas d'Edit/Write avant « ok ».

Plan > 3 fichiers → le signaler en tête.

## Phase 2 — Exécution incrémentale

Pour chaque étape du plan :
1. Edit ciblé (diff minimal).
2. Test ciblé (commande du projet : `npm test -- <fichier>`, `node --test <fichier>`, `pytest <fichier>`, `gradlew :<module>:test`…).
3. Vert → étape suivante. Rouge → corriger avant d'avancer ; 2 échecs consécutifs → stop, rapporter sortie réelle.

Écart au plan (fichier imprévu, approche différente) → revenir en Phase 1, redemander validation.

## Fin

- Aucune affirmation « fait / vert » sans sortie de commande fraîche.
- Rapport : étapes faites, tests lancés + résultat réel, reste à faire.
- Mettre à jour `.claude/SESSION_MEMORY.md` (skill `memoire-projet`).
