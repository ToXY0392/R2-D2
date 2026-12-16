# Feuille de route — R2 pour Windows 11

[🇬🇧 English](ROADMAP.md) · 🇫🇷 Français

**Objectif :** une **application Windows 11 stable** où R2 gère tes fichiers. Plan : [docs/PLAN-windows-app.md](docs/PLAN-windows-app.md) (en anglais).

**Contraintes :** fichier du modèle sous 10 Go · le local d'abord · R2 garde son visuel, ses bips et son comportement calme.

<img src="docs/assets/divider.svg" alt="" width="100%">

## Fait — Réécriture en C# (.NET 10, WPF)

- [x] Étapes 0 à 2 — Essai du modèle (Ministral 3 14B), moteur de fichiers avec journal et annulation, appels d'outils ([app/](app/README.md))
- [x] Étape 3 — Fenêtre Windows 11 avec le visuel, les bips et les sous-titres de R2 ; lecture des PDF, DOCX et XLSX
- [x] Étape 4 — Transcription vocale locale : un clic pour parler, un clic pour envoyer, avec aperçu en direct
- [x] Étape 5 — Permissions et écran de première utilisation
- [x] Interface — panneaux de console, menu coulissant avec les réglages, animation de démarrage

<img src="docs/assets/divider.svg" alt="" width="100%">

## Ensuite, dans cet ordre

1. [ ] Fiabilité — R2 n'annonce jamais une action qui n'a pas été faite (fait, #139) ; banc avec les vraies phrases du propriétaire (#117)
2. [ ] Étape 7a, 7b — Explorateur de fichiers : parcourir, puis agir ([plan](docs/PLAN-windows-app.md#step-7--the-file-explorer))
3. [ ] Étape 7c, 7d — Explorateur : chercher et prévisualiser, puis travailler avec R2
4. [ ] Le langage courant : contexte, noms approximatifs, les mots de l'utilisateur
5. [ ] R2 et Windows : le couple qui se chamaille
6. [ ] Pouvoirs en plus, une case chacun, décochée par défaut : ouvrir des programmes, lancer des commandes, terminal avec mode administrateur (#105, #13)
7. [ ] Automatisations (#14, #15, #23, #24), mémoire (#57)

<img src="docs/assets/divider.svg" alt="" width="100%">

## Bien plus tard

- [ ] Étape 6 — Installeur prouvé sur un PC neuf, puis proposé au téléchargement (construit ; pas d'autre PC pour l'essayer pour l'instant)
- [ ] Étude — Bases de sons de R2 : les licences d'abord, aucun téléchargement pour l'instant
- Spotify léger (#83), Internet dans ton navigateur (#84)

<img src="docs/assets/divider.svg" alt="" width="100%">

## Brouillon (JavaScript) — seulement les corrections bloquantes

- [x] Lire, créer, déplacer, renommer, copier ; Corbeille avec validation
- [x] Journal conservé, bouton nouvelle conversation, banc de phrases
- [x] Noms de fichiers résolus par l'application, appel d'outil forcé (banc 10/10 avec Ministral 3 14B)

---

Branches : `feat/*` → `dev/integration` → test → `main`.
