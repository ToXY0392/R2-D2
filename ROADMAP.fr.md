# Feuille de route — R2 pour Windows 11

[🇬🇧 English](ROADMAP.md) · 🇫🇷 Français

**Objectif :** une **application Windows 11 stable** où R2 gère tes fichiers. Plan : [docs/PLAN-windows-app.md](docs/PLAN-windows-app.md) (en anglais).

**Contraintes :** fichier du modèle sous 10 Go · le local d'abord · R2 garde son visuel, ses bips et son comportement calme.

<img src="docs/assets/divider.svg" alt="" width="100%">

## Maintenant — Réécriture en C# (.NET 10, WPF)

- [x] Étape 0 — Essayer Qwen 3.5 9B sur l'application actuelle (Ministral 3 14B conservé)
- [x] Étape 1 — Moteur de fichiers sans IA, avec journal et annulation ([app/](app/README.md))
- [x] Étape 2 — Connexion au modèle et appels d'outils, en console (banc de phrases 24/25)
- [x] Étape 3 — Fenêtre Windows 11 avec le visuel, les bips et les sous-titres de R2 ; lecture des PDF, DOCX et XLSX
- [x] Étape 4 — Transcription vocale locale en écoute continue
- [x] Étape 5 — Permissions et écran de première utilisation
- [x] Interface — panneaux de console, menu coulissant avec les réglages, animation de démarrage
- [ ] Étape 6 — Installeur, lancement avec Windows, téléchargement des modèles (écrit ; pas essayé sur un PC neuf)
- [ ] Étape 7 — Explorateur de fichiers complet : parcourir, agir, chercher et prévisualiser, travailler avec R2 ([plan](docs/PLAN-windows-app.md#step-7--the-file-explorer))
- [ ] Étude — Bases de sons de R2 : les licences d'abord, aucun téléchargement pour l'instant

<img src="docs/assets/divider.svg" alt="" width="100%">

## Brouillon (JavaScript) — seulement les corrections bloquantes

- [x] Lire, créer, déplacer, renommer, copier ; Corbeille avec validation
- [x] Journal conservé, bouton nouvelle conversation, banc de phrases
- [x] Noms de fichiers résolus par l'application, appel d'outil forcé (banc 10/10 avec Ministral 3 14B)

<img src="docs/assets/divider.svg" alt="" width="100%">

## Plus tard

- Pouvoirs en plus, une case chacun, décochée par défaut : ouvrir des programmes, lancer des commandes, terminal avec mode administrateur (#105)

Automatisations (#13, #14, #15, #23, #24), Spotify léger (#83), Internet dans ton navigateur (#84), thèmes (#59), lore (#7, #35, #37), mémoire (#57).

---

Branches : `feat/*` → `dev/integration` → test → `main`.
