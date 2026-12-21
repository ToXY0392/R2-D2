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
- [x] Carte d’état — lampes qui suivent sa voix et son humeur ; avancement des copies et déplacements longs dans la conversation ; suppression demandée sur une ligne, en grognant
- [x] Fiabilité — R2 n'annonce jamais une action qui n'a pas été faite (#139) ; banc avec les vraies phrases du propriétaire (#117)

<img src="docs/assets/divider.svg" alt="" width="100%">

## Ensuite, dans cet ordre

1. [ ] **Spotify dans l'application** (#83). Le mini lecteur est dessiné dans la maquette. Les règles développeur de Spotify interdisent un assistant qui permet de piloter Spotify à la voix : l'approche est à décider avant tout code (les commandes multimédia de Windows sont une option)
2. [ ] **Porter le nouveau design dans l'application** : conversation sans bulles (cartes pour la copie et la suppression seulement), en-tête, tâches en cours, barre de chat, tiroir, fenêtres internes à R2 ([maquette](docs/design/maquette-r2.html), [storybook](docs/design/storybook.html))
3. [ ] Brancher ce qui est codé et testé mais pas encore visible : rapport du jour (#24), surveillance de dossier (#15), sauvegarde ZIP (#22), sélection de l'explorateur transmise au modèle (#143), habitudes apprises (#25)
4. [ ] **Étape 7, explorateur de fichiers : en chantier** ([plan](docs/PLAN-windows-app.md#step-7--the-file-explorer))
   - 7a parcourir et 7b agir : première version livrée (#140, #141) ; design et mise en page à revoir
   - 7c chercher et prévisualiser (#142) : première version livrée, pas encore essayée à l’écran ; puis 7d travailler avec R2 (#143) : la logique est écrite, pas branchée dans la fenêtre
   - [x] Copies de dossiers plus rapides (méthode de rustyfiles, notre propre code C#) : le plan est fait avant le premier octet (gros fichiers de plus de 8 Mo d'abord, petits alternés entre dossiers), puis plusieurs fichiers sont copiés à la fois, autant que le disque le permet (1 pour disque dur ou clé, 2 réseau, jusqu'à 16 NVMe ; le plus lent de la source et de la destination compte). Un déplacement sur le même disque reste un simple renommage. Barre jaune, Stop, journal d'annulation et dossiers autorisés inchangés. Banc, 10 000 petits fichiers sur NVMe : 5,1 s un par un, 1,9 s en parallèle
   - [ ] L'essayer sur une clé et un disque réseau, et garder le banc dans `docs/bench`
   - [ ] Revue du design de l'explorateur avec les plugins `frontend-design` et `ui-ux-pro-max` ; schémas des docs avec `diagram-design`
5. [ ] Design : écran d'accueil et animation (#172) — porté dans l'app et vérifié à l'écran (branches `design/home-screen-refresh`, `design/chat-bar`) : ouverture sur la carte d'état avec le nom de l'humeur, carte sans cadre, côtés de la conversation, cartes copie et corbeille, boutons de réponse, barre de chat (le micro s'ouvre en capsule avec l'onde de lampes pendant l'écoute, la plaque d'envoi passe au jaune avec du texte, saisie multiligne : Entrée envoie, Maj+Entrée va à la ligne), fenêtre markdown avec bouton COPIER, réponses mises en couleurs (titre, numéros, étiquettes), chemins et liens Internet cliquables, engrenage sur l'écran d'accueil, tiroir, clés et réglages en cartes simples à fine ligne bleue ; R2 sait afficher et créer des fichiers markdown (outils `afficher_markdown`, `creer_markdown`). Les listes déroulantes ont maintenant le style de R2 (pas encore jugé). Reste : fond animé, glissement de la carte à l'ouverture, séparateur animé ; le nouveau design (point 2) en remplace une partie
6. [ ] Le langage courant : contexte, noms approximatifs, les mots de l'utilisateur — en chantier : banc de 1085 phrases (776 réussies le 18/12/2026), corrections en cours (#144)
7. [ ] R2 et Windows : le couple qui se chamaille
8. [ ] Avant d'ajouter des pouvoirs : outils chargés par contexte (fichiers, mail, GitHub), pour ne pas noyer le modèle ; un banc de phrases par groupe d'outils (#169 ; les groupes d'outils existent, comportement inchangé par défaut)
9. [ ] Pouvoirs en plus, une case chacun, décochée par défaut : ouvrir des programmes, lancer des commandes, terminal avec mode administrateur (#105, #13)
   - [ ] Avant le premier de ces pouvoirs : le plugin `security-guidance` relit chaque changement du code qui déplace, renomme ou supprime (installé) ; `context7` vérifie les API .NET 10, WPF et LM Studio avant de coder (installé)
   - Lancement de programmes d'abord : liste fermée détectée (menu Démarrer, Store), sans arguments, alias de l'utilisateur, choix affichés si plusieurs programmes collent, journal
   - Ensuite : fichier + programme, dossier dans un éditeur, profils (« mode travail ») avec les automatisations
10. [ ] Mails en lecture seule : R2 recense la boîte (IMAP d'abord, puis Gmail et Outlook), une case par fournisseur, décochée par défaut (#170)
11. [ ] GitHub maîtrisé, une case par palier, décochée par défaut : lecture, puis écriture douce, puis git local, puis push et PR (jamais de merge ni d'action destructive) (#171)
   - Cadre codé, pas confié au modèle : liste fermée d'outils, dépôts autorisés, `main` protégée, confirmation dans le chat, contenu GitHub traité comme donnée, journal
   - Un banc de phrases GitHub par palier avant de l'activer
12. [ ] Automatisations (#14, #15, #23, #24), mémoire (#57)

<img src="docs/assets/divider.svg" alt="" width="100%">

## Bien plus tard

- [ ] Étape 6 — Installeur prouvé sur un PC neuf, puis proposé au téléchargement (construit ; pas d'autre PC pour l'essayer pour l'instant)
- [ ] Étude — Bases de sons de R2 : les licences d'abord, aucun téléchargement pour l'instant
- [ ] Vidéos de démonstration avec le plugin `hyperframes` (installé), une fois l'explorateur terminé
- Internet dans ton navigateur (#84)

<img src="docs/assets/divider.svg" alt="" width="100%">

## Brouillon (JavaScript) — seulement les corrections bloquantes

- [x] Lire, créer, déplacer, renommer, copier ; Corbeille avec validation
- [x] Journal conservé, bouton nouvelle conversation, banc de phrases
- [x] Noms de fichiers résolus par l'application, appel d'outil forcé (banc 10/10 avec Ministral 3 14B)

---

Branches : `feat/*` → `dev/integration` → test → `main`.
