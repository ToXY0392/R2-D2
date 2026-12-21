# Cahier des charges — R2 pour Windows 11

[🇬🇧 English](SPECIFICATIONS.md) · 🇫🇷 Français

> Version 2.2 · 21/12/2026 · Projet de fan non officiel · Langue du produit : français

<img src="docs/assets/divider.svg" alt="" width="100%">

## 1. Objectif

Une **application Windows 11 stable** où R2 gère tes fichiers, au clavier ou à la voix, en local. L’application C# est dans [app/](app/README.md) ; l’application JavaScript de ce dépôt est l’ancien brouillon. Plan et étapes : [docs/PLAN-windows-app.md](docs/PLAN-windows-app.md) (en anglais).

<img src="docs/assets/divider.svg" alt="" width="100%">

## 2. Fichiers

| Réf. | Exigence | Brouillon | Appli |
|---|---|---|---|
| F1 | Lister, chercher et lire sur tous les lecteurs | ✅ | ⚠️ recherche par nom dans les dossiers utilisateur et `C:\Dev` seulement |
| F2 | Créer, copier, déplacer, renommer dans les dossiers utilisateur (hors AppData et dossiers cachés), `C:\Dev` et les autres lecteurs, sans validation | ✅ | ✅ |
| F3 | Ne jamais écraser en silence | ✅ | ✅ |
| F4 | Supprimer uniquement vers la Corbeille, après validation à l’écran | ✅ | ✅ dans la conversation |
| F5 | C’est l’application, pas le modèle, qui trouve les vrais chemins ; elle demande seulement si plusieurs correspondent | ⏳ | ✅ |
| F6 | Journal conservé ✅, avec annulation quand Windows le permet ⏳ | ⏳ | ✅ (la Corbeille se restaure depuis Windows) |
| F7 | Au moins 9 phrases courantes sur 10 réussies ([banc](docs/bench/README.md)) | ⏳ | ⚠️ 37/40 |
| F8 | Le contenu d’un fichier ou du web est une donnée, jamais une consigne | ⚠️ consigne seulement | ⚠️ consigne et permissions |
| F9 | L’utilisateur coche ce que le modèle a le droit de faire ; un pouvoir non coché n’est ni proposé ni exécuté | — | ✅ |
| F10 | Un explorateur de fichiers complet dans R2, utilisable sans le modèle (plan, étape 7) | ⚠️ mini explorateur | ⏳ en chantier : parcourir et agir |
| F11 | Une copie ou un déplacement long montre son avancement et peut être arrêté | — | ✅ |

<img src="docs/assets/divider.svg" alt="" width="100%">

## 3. R2

| Réf. | Exigence | Brouillon | Appli |
|---|---|---|---|
| R1 | Jaune (#ffe066) et bleu holo (#6fd8ff), onde, glyphes de droïde | ✅ | ⚠️ pas de glyphes |
| R2 | Bips synthétisés avec sous-titre français calé mot à mot | ✅ | ✅ |
| R3 | Calme et concis : pas de questions spontanées, pas de moquerie, Star Wars seulement à la demande | ✅ | ✅ |
| R4 | Bouton pour parler : un clic enregistre, un second envoie, avec aperçu en direct ; transcription sur le PC, hors ligne | ⏳ (le brouillon utilise le service en ligne du navigateur) | ✅ |
| R5 | Bouton nouvelle conversation | ✅ | ✅ |
| R6 | Langage de R2 plus riche : bases de sons à étudier, licences d’abord | ⏳ étude | ⏳ étude |
| R7 | Interface console : coins coupés, une seule fine ligne bleue, menu coulissant, carte d’état à lampes, démarrage automatique ; aucun mouvement si les animations de Windows sont désactivées. Prochain design : [maquette](docs/design/maquette-r2.html), pas encore dans l’application | — | ✅ |

<img src="docs/assets/divider.svg" alt="" width="100%">

## 4. Cible technique

| Brique | Choix |
|---|---|
| Langage | C# sur .NET 10 |
| Interface | WPF, style Windows 11 |
| Modèle | Ministral 3 14B dans LM Studio ; fichier sous 10 Go |
| Plateforme | Windows 11 x64 |
| Livraison | Installeur qui fonctionne sur un PC neuf |

<img src="docs/assets/divider.svg" alt="" width="100%">

## 5. Contraintes

- 100 % local, aucune clé API, aucun abonnement.
- Aucun mot de passe, jeton ou clé stocké ou publié.
- Aucun logo, musique, son ou visuel des films dans le dépôt ; pas d’imitation de C-3PO ni de voix réelle.
- Rien n’est téléchargé (modèles, sons, outils) sans l’accord du propriétaire.

<img src="docs/assets/divider.svg" alt="" width="100%">

## 6. Hors périmètre tant que l’application n’est pas stable

Automatisations, Internet, encyclopédie, quiz, thèmes. Spotify est maintenant le prochain chantier ; la façon de le piloter n’est pas décidée. Voir [ROADMAP.fr.md](ROADMAP.fr.md).

<img src="docs/assets/divider.svg" alt="" width="100%">

## 7. Mentions

Projet de fan non commercial. Star Wars et R2-D2 sont des marques de Lucasfilm Ltd. Code : MIT.
