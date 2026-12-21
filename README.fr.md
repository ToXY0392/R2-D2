<div align="center">

<img src="docs/assets/title.fr.svg" alt="R2-D2" width="820">

[🇬🇧 English](README.md) · 🇫🇷 Français

</div>

**Un assistant local, à la voix ou au clavier, qui gère les fichiers d’un PC Windows 11.** Le modèle de langage et la reconnaissance vocale tournent sur la machine : ni service en ligne, ni clé d’API.

<div align="center"><img src="docs/assets/carousel.svg" alt="Trois vues de la maquette : accueil, conversation et tiroir" width="860"><br><sub>Maquette de l’interface avec des données d’exemple. L’application suit ce design.</sub></div>

<img src="docs/assets/divider.svg" alt="" width="100%">

## Ce que fait l’application

| Domaine | Détail |
|---|---|
| Fichiers | Lister, chercher, lire et résumer (texte, PDF, DOCX, XLSX), créer, copier, déplacer, renommer, compresser, mettre à la Corbeille |
| Sécurité | Dossiers autorisés, permissions par action, aucun écrasement silencieux, confirmation avant suppression, journal d’annulation |
| Voix | Un clic sur le micro, on parle, un clic pour envoyer ; transcription sur le PC (français) |
| Musique | Lecture, pause, suivant, précédent et recherche dans l’application Spotify, par les commandes multimédia de Windows ; ni compte ni API web |
| Interface | Conversation sans bulles, mini lecteur, tâches en cours, tiroir, fenêtres internes ; les cartes du lecteur et des tâches se déplacent |

Une recherche s’ouvre dans Spotify et le choix du morceau reste manuel. Une fois « créer, déplacer, renommer, copier » coché, ces actions s’exécutent sans demander ; « Annuler l’action » les annule.

```mermaid
flowchart LR
  A[Voix ou clavier] --> B[Whisper] --> C[Ministral 3 14B choisit un outil] --> D[L’application résout les vrais chemins] --> E[Fichiers]
  D -.-> F[Journal d’annulation]
```

## Lancer depuis le code

Aucun téléchargement n’est publié. Prérequis : Windows 11 x64, [Git](https://git-scm.com/), [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0), [LM Studio](https://lmstudio.ai/) (ouvert une fois) avec **Ministral 3 14B Instruct 2512** (environ 9,6 Go). Les deux modèles de voix pèsent environ 550 Mo et 60 Mo.

```powershell
git clone https://github.com/ToXY0392/R2-D2.git
cd R2-D2
New-Item -ItemType Directory -Force "$env:LOCALAPPDATA\R2\models"
curl.exe -L -o "$env:LOCALAPPDATA\R2\models\ggml-large-v3-turbo-q5_0.bin" https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-large-v3-turbo-q5_0.bin
curl.exe -L -o "$env:LOCALAPPDATA\R2\models\ggml-base-q5_1.bin" https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base-q5_1.bin
dotnet publish app/R2.App -c Release -o "$env:LOCALAPPDATA\R2\app"
& "$env:LOCALAPPDATA\R2\app\R2.exe"
```

`installer\build.ps1` construit un installateur par utilisateur (nécessite [Inno Setup 6](https://jrsoftware.org/isinfo.php)). Ces étapes n’ont pas été essayées sur un PC vierge.

<img src="docs/assets/divider.svg" alt="" width="100%">

## État

| Élément | État |
|---|---|
| Opérations sur les fichiers, journal, permissions, voix | Fait |
| Refonte de l’interface | Fait |
| Pilotage de Spotify | Fait |
| Explorateur de fichiers | En cours : navigation et actions fonctionnelles ; recherche et aperçu non vérifiés |
| Installateur | Construit, non essayé sur un PC vierge |
| Mail, jeux | Non commencés (affichés comme indisponibles) |

Détails : [feuille de route](ROADMAP.fr.md) · [plan](docs/PLAN-windows-app.md) · [spécifications](SPECIFICATIONS.fr.md) · [application](app/README.md) · [banc de phrases](docs/bench/README.md).

## Design et contribution

Le design se travaille dans [docs/design](docs/design/) ([maquette](docs/design/maquette-r2.html), [storybook](docs/design/storybook.html), [palette](docs/design/palette.txt)). `main` et `dev/integration` sont protégées : travail sur une branche puis pull request. 184 tests automatiques pour l’application, 57 pour l’ancienne ébauche JavaScript ([AGENTS.md](AGENTS.md)).

---

<sub>Projet de fan non officiel et non commercial. Star Wars et R2-D2 sont des marques de Lucasfilm Ltd. Aucun logo, musique, extrait sonore ou illustration Star Wars n’est inclus ; les sons sont synthétisés.</sub>
