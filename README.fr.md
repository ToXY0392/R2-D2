<div align="center">

<img src="docs/assets/title.fr.svg" alt="R2-D2 — un droïde astromécano local pour ton PC Windows" width="820">

![Windows](https://img.shields.io/badge/Windows-11-6fd8ff?style=for-the-badge&labelColor=0a0d18)
![C#](https://img.shields.io/badge/C%23-.NET%2010-ffe066?style=for-the-badge&labelColor=0a0d18)
![Model](https://img.shields.io/badge/Cerveau-Ministral%2014B-6fd8ff?style=for-the-badge&labelColor=0a0d18)
![Voice](https://img.shields.io/badge/Voix-Whisper-ff4a3d?style=for-the-badge&labelColor=0a0d18)
![Local](https://img.shields.io/badge/100%25-local-ffe066?style=for-the-badge&labelColor=0a0d18)
![License](https://img.shields.io/badge/Licence-MIT-6fd8ff?style=for-the-badge&labelColor=0a0d18)

[🇬🇧 English](README.md) · 🇫🇷 Français

</div>

**Pilote tes fichiers Windows en langage courant, avec un modèle qui tourne sur ton propre PC.**

`C# / .NET 10` · `WPF` · `LLM local avec appel d’outils` · `sans cloud ni clé API`

*« Copie le dossier factures sur ma clé USB »* → le modèle choisit l’opération → l’application trouve les vrais chemins → elle agit et le journalise.

| Architecture visée | |
|---|---|
| **Inférence** | Ministral 3 14B servi en local par LM Studio, sous 10 Go |
| **Exécution** | Le modèle choisit seulement les outils ; les chemins sont résolus par le code, jamais devinés |
| **Sécurité** | Dossiers autorisés, aucun écrasement silencieux, suppression confirmée vers la Corbeille, journal avec annulation |
| **Interface** | Fenêtre Windows 11, voix et clavier, bips synthétisés de R2 |

*Base viable avec son interface console. Pas encore de téléchargement : voir [Essayer depuis le code](#-séquence-dallumage--essayer-depuis-le-code).*

<div align="center"><img src="docs/assets/screens/10-vue-complete.png" alt="Prochain design de R2 (maquette) : en-tête avec les lampes, tâches en cours et mini lecteur, conversation qui défile, sans bulles, barre de chat" width="820"><br>*Le nouveau design, en maquette : pas encore dans l’application.*</div>

```text
> ASTROMÉCANO ......... EN LIGNE
> CŒUR LOGIQUE ........ Ministral 3 14B (local)
> CAPTEURS AUDIO ...... Whisper (local)
> LIAISON EXTÉRIEURE .. aucune requise pour travailler
> PROTOCOLE ........... rien n’est écrasé, Corbeille sur accord
```

<div align="center"><img src="docs/assets/states.fr.svg" alt="Les quatre états de R2" width="820"></div>

<img src="docs/assets/divider.svg" alt="" width="100%">

## ⬢ Capacités · Ce que R2 fait aujourd’hui

Une **application Windows 11 en C#** où un petit droïde **s’occupe de tes fichiers** : il les trouve, les lit, les copie, les déplace, les renomme et, si tu es d’accord, les jette. Tout reste sur ton PC.

- 🗂️ **Fichiers** — lister, chercher, lire et résumer (texte, PDF, DOCX, XLSX), créer, copier, déplacer, renommer, compresser, Corbeille. L’application trouve les vrais fichiers à partir des noms que tu dis.
- 🧭 **Explorateur de fichiers (en chantier)** — dans le menu : lecteurs et clés USB, arbre des dossiers, liste et icônes, ouvrir, copier, déplacer, renommer, Corbeille, annuler, glisser-déposer. Il fonctionne sans le modèle. Son design, la recherche, l’aperçu et « Demander à R2 » restent à venir.
- ⚡ **Copies rapides** — la copie d’un dossier est planifiée avant le premier octet (gros fichiers d’abord, petits alternés entre dossiers), puis plusieurs fichiers sont copiés à la fois, autant que le disque le plus lent le permet : 1 pour un disque dur ou une clé, 2 en réseau, jusqu’à 16 en NVMe. Un déplacement sur le même disque reste un simple renommage. 10 000 petits fichiers en NVMe : 5,1 s un par un, 1,9 s maintenant.
- 📊 **Avancement** — une copie ou un déplacement long affiche une barre jaune dans la conversation, avec un bouton pour l’arrêter.
- 🛡️ **Permissions** — au premier lancement, tu coches ce que R2 a le droit de faire : lire, modifier, Corbeille. Seule la lecture est cochée au départ. La suppression te demande ton accord dans la conversation ; les changements sont journalisés et peuvent être annulés.
- 🎙️ **Voix** — clique sur le micro, parle, reclique pour envoyer. Ta phrase s’écrit pendant que tu la dis, transcrite sur ton PC.
- 🔊 **Toujours R2** — bips synthétisés, sous-titres en français, champ d’étoiles, et une carte de petites lampes qui suit sa voix et son humeur.
- 📝 **Fenêtres markdown** — une liste, un plan ou une fiche s’affiche dans une fenêtre de la conversation, avec un bouton COPIER. R2 peut aussi écrire le fichier `.md` (jamais par-dessus un fichier existant). Un chemin ou un lien Internet dans sa réponse est cliquable : l’explorateur Windows ou ton navigateur s’ouvre.
- ⌨️ **Saisie** — écris sur plusieurs lignes : Entrée envoie, Maj+Entrée passe à la ligne. L’engrenage en haut à droite ouvre les réglages.
- 🖥️ **Interface console** — animation de démarrage, cartes à fine ligne bleue, menu coulissant, et une carte qui montre ce que fait R2 et son humeur : en attente, réception, calcul en cours, transmission. Les réponses sont mises en couleurs (titre, numéros, étiquettes). Quand il demande à jeter quelque chose, il grogne d’abord.

> [!WARNING]
> Une fois « créer, déplacer, renommer, copier » coché, R2 le fait **sans demander**. Une phrase mal comprise peut placer un fichier au mauvais endroit ; « Annuler l’action » le remet en place.

```mermaid
%%{init: {"theme":"base","themeVariables":{"primaryColor":"#060c18","primaryTextColor":"#6fd8ff","primaryBorderColor":"#6fd8ff","lineColor":"#c99a00"}}}%%
flowchart LR
  A{{"Ta voix ou ton clavier"}} --> B{{"Whisper<br/>transcrit"}} --> C{{"Ministral<br/>choisit l’outil"}} --> D{{"L’application<br/>trouve les vrais chemins"}} --> E{{"Tes fichiers"}}
  D -.-> F{{"Journal<br/>annuler"}}
  classDef gold fill:#060c18,stroke:#ffe066,color:#ffe066,stroke-width:2px
  class C,E gold
```

<img src="docs/assets/divider.svg" alt="" width="100%">

## ⬢ Projection holo · Le prochain design (maquette seulement)

L’interface a été redessinée dans une maquette animée. **Elle n’est pas encore dans l’application** : l’application, elle, a encore l’ancien look, et les données ci-dessous sont inventées.

<div align="center">
<img src="docs/assets/screens/01-accueil.png" alt="Écran d’accueil : en-tête avec les lampes logiques, conversation qui défile, sans bulles, barre de chat unique" width="410">
<img src="docs/assets/screens/02-ecoute.png" alt="Écoute : le micro comlink dans la barre de chat" width="410">
<img src="docs/assets/screens/03-musique-spotify.png" alt="Mini lecteur de musique dans l’en-tête" width="410">
<img src="docs/assets/screens/04-copies.png" alt="Une copie de dossier dans la conversation" width="410">
<img src="docs/assets/screens/07-taches.png" alt="Tâches en cours dépliées sous l’en-tête" width="410">
<img src="docs/assets/screens/08-tiroir-jeux.png" alt="Tiroir du menu avec la liste des jeux" width="410">
<img src="docs/assets/screens/09-reglages-comptes.png" alt="Fenêtre des réglages, onglet Comptes" width="410">
<img src="docs/assets/screens/12-resume-document.png" alt="Un document résumé en quelques lignes" width="410">
<img src="docs/assets/screens/14-copie-conversation.png" alt="Une carte de copie dans la conversation" width="410">
<img src="docs/assets/screens/15-renommage.png" alt="Renommage de fichiers en série" width="410">
<img src="docs/assets/screens/17-sauvegarde-zip.png" alt="Sauvegarde ZIP avec quatre tâches en cours" width="410">
<img src="docs/assets/screens/18-bilan-du-jour.png" alt="Bilan de la journée" width="410">
<img src="docs/assets/screens/20-fichiers.png" alt="Fenêtre des fichiers par-dessus la conversation" width="410">
</div>

- Une conversation qui monte et s’efface comme au début d’un film, sans bulles : R2 à gauche, toi à droite. Seules les questions de copie et de suppression ont une carte.
- Un en-tête avec les lampes de R2 au centre, l’indicateur des tâches en cours à gauche et un mini lecteur de musique à droite.
- Une seule barre de chat, le micro à gauche et la flèche d’envoi à droite.
- Un tiroir : fichiers, mail, musique, jeux, réglages.
- Des fenêtres qui s’ouvrent et se déplacent à l’intérieur de R2 (réglages à onglets, fichiers, mail).

Télécharge le dépôt et ouvre [la maquette](docs/design/maquette-r2.html) dans un navigateur (ajoute `#demo` à l’adresse pour le scénario joué), ou le [storybook](docs/design/storybook.html) pour chaque composant.

<img src="docs/assets/divider.svg" alt="" width="100%">

## ⬢ Séquence d’allumage · Essayer depuis le code

Il n’y a **pas encore de téléchargement**. Il faut Windows 11 x64, [Git](https://git-scm.com/), le [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) et [LM Studio](https://lmstudio.ai/) (à ouvrir une fois) avec **Ministral 3 14B Instruct 2512** (environ 9,6 Go). Les deux modèles vocaux ci-dessous pèsent environ 550 Mo et 60 Mo (le petit sert seulement à afficher ta phrase pendant que tu parles).

```powershell
git clone https://github.com/ToXY0392/R2-D2.git
cd R2-D2
New-Item -ItemType Directory -Force "$env:LOCALAPPDATA\R2\models"
curl.exe -L -o "$env:LOCALAPPDATA\R2\models\ggml-large-v3-turbo-q5_0.bin" https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-large-v3-turbo-q5_0.bin
curl.exe -L -o "$env:LOCALAPPDATA\R2\models\ggml-base-q5_1.bin" https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base-q5_1.bin
dotnet publish app/R2.App -c Release -o "$env:LOCALAPPDATA\R2\app"
& "$env:LOCALAPPDATA\R2\app\R2.exe"
```

`installer\build.ps1` fabrique un installeur par utilisateur, `installer\out\R2-Setup.exe` (il faut [Inno Setup 6](https://jrsoftware.org/isinfo.php)). R2 démarre lui-même le serveur de LM Studio et charge le modèle. Ces étapes n’ont pas été essayées sur un PC neuf.

<img src="docs/assets/divider.svg" alt="" width="100%">

## ⬢ Journal de mission · Où on en est

| Étape | Contenu | État |
|---|---|---|
| 0–2 | Essai du modèle, moteur de fichiers, connexion au modèle | ![FAIT](https://img.shields.io/badge/-FAIT-6fd8ff?style=flat-square) |
| 3 | Fenêtre avec le visuel et les bips de R2, lecture de documents | ![FAIT](https://img.shields.io/badge/-FAIT-6fd8ff?style=flat-square) |
| 4 | Transcription vocale locale | ![FAIT](https://img.shields.io/badge/-FAIT-6fd8ff?style=flat-square) |
| 5 | Permissions et écran de première utilisation | ![FAIT](https://img.shields.io/badge/-FAIT-6fd8ff?style=flat-square) |
| UI | Interface console | ![FAIT](https://img.shields.io/badge/-FAIT-6fd8ff?style=flat-square) |
| UI | Design de l’écran d’accueil : barre de chat, fenêtres markdown, menu et réglages en cartes (première version, #172) | ![FAIT](https://img.shields.io/badge/-FAIT-6fd8ff?style=flat-square) |
| — | Fiabilité : aucune action annoncée sans être faite ; banc avec de vraies phrases  | ![FAIT](https://img.shields.io/badge/-FAIT-6fd8ff?style=flat-square) |
| 7 | Copies de dossiers plus rapides : planifiées d’abord, plusieurs fichiers à la fois (#176) | ![FAIT](https://img.shields.io/badge/-FAIT-6fd8ff?style=flat-square) |
| 7 | Explorateur de fichiers complet : parcourir et agir fonctionnent, le reste est à venir | ![EN CHANTIER](https://img.shields.io/badge/-EN%20CHANTIER-ffe066?style=flat-square) |
| UI | Nouveau design : en-tête, tiroir, fenêtres internes, mini lecteur ([maquette](docs/design/maquette-r2.html)) | ![MAQUETTE](https://img.shields.io/badge/-MAQUETTE%20SEULE-ffe066?style=flat-square) |
| — | Spotify dans l’application : approche à décider | ![ENSUITE](https://img.shields.io/badge/-ENSUITE-ffe066?style=flat-square) |
| 6 | Installeur et téléchargement des modèles (écrits ; pas essayés sur un PC neuf) | ![À ESSAYER](https://img.shields.io/badge/-%C3%80%20ESSAYER-ffe066?style=flat-square) |

Aux deux derniers passages (20/12/2026), 38 puis 37 phrases d’essai sur 40 ont réussi avec le vrai modèle ; 10 d’entre elles ont servi au réglage, 15 sont les formulations du propriétaire. Le banc de 1085 phrases de langage courant en a réussi 776 (18/12/2026). Détails : [banc](docs/bench/README.md) (en anglais) · [plan](docs/PLAN-windows-app.md) (en anglais) · [roadmap](ROADMAP.fr.md) · [cahier des charges](SPECIFICATIONS.fr.md) · [application](app/README.md) (en anglais).

<img src="docs/assets/divider.svg" alt="" width="100%">

## ⬢ Archives · Le brouillon actuel

Une application Node.js et HTML qui utilise LM Studio avec Ministral 3 14B. Elle ne reçoit plus que les corrections bloquantes. Limite connue : 10 réussites sur 10 sur les phrases de fichiers qui ont servi au réglage ; les autres formulations ne sont pas mesurées.

```powershell
git clone https://github.com/ToXY0392/R2-D2.git
cd R2-D2
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

L’installeur télécharge Node.js, LM Studio, le modèle (9,6 Go) et une encyclopédie Star Wars. Options : `-SkipEncyclo`, `-SkipModel`, `-WriteRoot "D:\MonDossier"`.

> [!WARNING]
> Le brouillon déplace, renomme et copie dans tes dossiers, `C:\Dev` et les autres lecteurs **sans demander**. Une demande mal comprise peut placer un fichier au mauvais endroit.

<img src="docs/assets/divider.svg" alt="" width="100%">

## ⬢ Banque de données · Documentation

[AGENTS.md](AGENTS.md) pour les agents IA · [SKILLS.md](SKILLS.md) ce que R2 sait faire · [STATUS_REPORT.md](STATUS_REPORT.md) état actuel

**Design** — le look se travaille dans [docs/design](docs/design/) avant d’arriver dans l’application : la [maquette](docs/design/maquette-r2.html), le [storybook](docs/design/storybook.html) et la [palette](docs/design/palette.txt).

**Contribuer** — `main` et `dev/integration` sont protégées : on travaille sur une branche `feat/…`, on ouvre une pull request, et la CI (`dotnet test app/R2.slnx` pour l’application, tests de syntaxe et de contrat pour le brouillon) doit être verte. Commits au format Conventional Commits. 176 tests automatiques pour l’application et 57 pour le brouillon ; la suite est dans la [roadmap](ROADMAP.fr.md).

---

<sub>Projet de fan non officiel et non commercial. Star Wars et R2-D2 sont des marques de Lucasfilm Ltd. Aucun logo, musique, son ou image des films n’est inclus : tous les sons sont synthétisés. Le brouillon télécharge du contenu du [Star Wars Wiki FR](https://starwars.fandom.com/fr) (CC BY-SA 3.0).</sub>

<div align="center"><img src="docs/assets/footer.fr.svg" alt="Que la Force soit avec toi" width="820"></div>
