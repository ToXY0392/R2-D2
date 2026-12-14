<div align="center">

<img src="docs/assets/banner.fr.svg" alt="R2-D2 — un droïde astromécano local pour ton PC Windows" width="100%">

[![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-0a0d18?style=for-the-badge&logo=windows&logoColor=6fd8ff)](#-épisode-iv--le-matériel)
[![Node.js](https://img.shields.io/badge/Node.js-LTS-0a0d18?style=for-the-badge&logo=nodedotjs&logoColor=ffe066)](https://nodejs.org)
[![LM Studio](https://img.shields.io/badge/LM%20Studio-IA%20locale-0a0d18?style=for-the-badge&logoColor=6fd8ff)](https://lmstudio.ai)
[![Modèle](https://img.shields.io/badge/Ministral%203-14B%20Q5__K__M-0a0d18?style=for-the-badge&logoColor=ffe066)](https://huggingface.co/mistralai/Ministral-3-14B-Instruct-2512-GGUF)
[![Tests](https://img.shields.io/github/actions/workflow/status/ToXY0392/R2-D2/test.yml?branch=main&style=for-the-badge&label=tests&labelColor=0a0d18&color=1d4fa3)](https://github.com/ToXY0392/R2-D2/actions/workflows/test.yml)
[![Cloud](https://img.shields.io/badge/Cloud-aucun-0a0d18?style=for-the-badge&logoColor=6fd8ff)](#-épisode-vii--vie-privée)
[![Licence](https://img.shields.io/badge/Licence-MIT-0a0d18?style=for-the-badge&logoColor=ffe066)](LICENSE)

[🇬🇧 English](README.md) · 🇫🇷 Français

</div>

---

<div align="center">

*Il n'y a pas si longtemps, sur un bureau tout proche…*

**Un petit droïde bleu et blanc s'est réveillé dans un PC Windows.**<br>
Il ne parle pas le basic : il **bipe**.<br>
Heureusement, son module de traduction affiche chaque mot en **sous-titres jaunes**.

</div>

---

## ✦ Épisode I — Ce que fait R2

| | |
|---|---|
| 🔊 **Parle comme R2** | Chaque réponse est une suite de bips, sifflets et grognements synthétisés (Web Audio, aucun son de film). Le sous-titre français apparaît mot à mot, calé sur les bips. |
| 🌌 **Connaît la galaxie** | Une copie locale du Star Wars Wiki français (~35 000 pages), consultée à chaque question, avec une table d'alias VF/VO (*Darth Vader* = *Dark Vador*). Si ce n'est pas dans les archives, R2 répond *« Rien dans la base de données »* au lieu d'inventer. |
| 🗂️ **S'occupe de tes fichiers** | Liste, lit et cherche sur tous les lecteurs (clés USB annoncées au branchement). Lit les **PDF, Word et Excel**. Trouve les doublons. N'écrit **que** dans un dossier autorisé ; ne supprime **que** vers la Corbeille, **après ton OK**. |
| 🛰️ **Surveille le PC** | Processeur, mémoire et disques dans l'onglet Puce. Notifications Windows signées R2. |
| 🎙️ **Écoute** | Clique sur le casque et parle ; l'écoute se coupe toute seule après 15 s. |
| 🧠 **Se souvient** | Ta conversation survit au rechargement. |
| 🔁 **Ne reste jamais en panne** | Si LM Studio s'arrête, R2 le relance et répond quand même. |
| 🏆 **Cache des secrets** | Des succès, un mini-jeu de réflexes, un quiz de 10 questions… et le nom de son créateur, écrit en glyphes de droïde jusqu'à ce que tu le mérites. |

## ✦ Épisode II — Caractère

R2 est **loyal, têtu, courageux et espiègle**. Chaleureux et joueur avec toi (tu es son ami, pas un droïde de protocole), taquin à petites doses, vraiment insolent seulement avec l'Empire. Il ne sort jamais de son rôle, ne parle jamais comme un assistant, et son humeur s'affiche à l'écran, sans didascalies dans les sous-titres.

## ✦ Épisode III — Installation, une seule commande

```powershell
git clone https://github.com/ToXY0392/R2-D2.git
cd R2-D2
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

L'installeur fait tout (et peut être relancé sans risque) :
Node.js → LM Studio → modèle Ministral 3 14B (9,6 Go) → zone d'écriture → lecteurs de documents → interface → encyclopédie (~20 min) → `R2.exe` + raccourci **R2-D2** sur le Bureau et dans le menu Démarrer.

Options : `-WriteRoot "D:\MonDossier"` · `-SkipEncyclo` · `-SkipModel`

> 🤖 **Tu utilises un agent IA ?** Donne-lui l'adresse de ce dépôt et dis *« installe-le »*. Tout ce qu'il lui faut est dans [AGENTS.md](AGENTS.md).

## ✦ Épisode IV — Le matériel

| | Minimum | Conseillé (testé) |
|---|---|---|
| Système | Windows 10 64 bits | Windows 11 |
| Carte graphique | n'importe laquelle (repli sur le processeur, lent) | 12 à 16 Go de mémoire vidéo, testé sur **AMD RX 7900 GRE 16 Go** |
| Mémoire | 16 Go | 32 Go |
| Disque | 15 Go libres | SSD |
| Vitesse | — | ~16 jetons/s, premier mot en ~0,4 s |

## ✦ Épisode V — Utilisation

Double-clique sur **R2-D2**. Touche le point qui pulse pour le réveiller.

- ⌨️ **Écrire** : le bouton écran.
- 🎙️ **Parler** : le bouton casque holo.
- 🤖 **Centre de contrôle** : l'icône R2, en haut à gauche.
  **R2** (nom, volume, succès, mini-jeu) · **Fichiers** (mini Explorateur) · **Puce** (modèle, vitesse, santé du PC, encyclopédie) · **Système** (autorisations, règles, langue, démarrage).
- 🇬🇧 L'interface est en français par défaut ; passe-la en anglais dans **Système**.

## ✦ Épisode VI — Autorisations

Rien ne se fait sans une case cochée dans **Système → Autorisations** :

| Autorisation | Par défaut | Ce qu'elle permet |
|---|---|---|
| Lire | ✅ | Lister, lire, chercher sur tous les lecteurs ; lire les documents ; trouver les doublons |
| Écrire | ✅ | Créer, écrire, déplacer, seulement dans la zone d'écriture |
| Corbeille | ⬜ | Mettre à la Corbeille, **avec validation à l'écran à chaque fois** |
| Relance de l'IA | ✅ | Relancer LM Studio s'il s'arrête |
| Notifications | ✅ | Afficher des notifications Windows |
| Encyclopédie | ✅ | Mise à jour hebdomadaire du wiki, en lecture seule |

## ✦ Épisode VII — Vie privée

Tes conversations, tes fichiers et le modèle restent sur ton PC. Seul trafic réseau : les téléchargements faits une fois à l'installation, et les mises à jour de l'encyclopédie (si tu les autorises).

## ✦ Épisode VIII — L'intérieur du droïde

```
index.html          le droïde : interface, bips, sous-titres, quiz, tiroir
local/server.js     le pont (port 8787) : LM Studio en streaming, outils, autorisations, relance auto
local/encyclo.js    les archives : téléchargement du wiki, mises à jour, recherche BM25 + alias.json
local/docs.js       lecteurs de documents (PDF, Word, Excel) dans un processus isolé
local/test/         tests de contrat, lancés sous Windows par GitHub Actions
local/exe/          lanceur R2.exe (C#), icône, raccourcis
install.ps1         installation complète
```

Prochaine étape : une coque native en Rust (Tauri) à la place de `R2.exe`, puis un cœur Rust derrière le même contrat testé. Voir la [roadmap](ROADMAP.fr.md).

## ✦ Épisode IX — Documentation et branches

[SPECIFICATIONS.fr.md](SPECIFICATIONS.fr.md) cahier des charges · [SKILLS.md](SKILLS.md) ce que R2 sait faire · [ROADMAP.fr.md](ROADMAP.fr.md) où il va · [AGENTS.md](AGENTS.md) pour les agents IA · [docs/COPILOT_QUEUE.md](docs/COPILOT_QUEUE.md) tâches pour GitHub Copilot

`main` stable · `dev/integration` intégration · `feat/*` travail en cours. `main` et `dev/integration` ne changent que par une PR avec les tests au vert.

---

<sub>Projet de fan non officiel et non commercial. Star Wars et R2-D2 sont des marques de Lucasfilm Ltd. Aucun logo, musique, son ou image des films n'est inclus : les bannières sont des dessins originaux et tous les sons sont synthétisés. Contenu de l'encyclopédie : [Star Wars Wiki FR](https://starwars.fandom.com/fr), CC BY-SA 3.0, téléchargé à l'installation. Modèle : Ministral 3 de Mistral AI, Apache 2.0.</sub>

<div align="center"><b>Que la Force soit avec toi.</b> 🔵⚪</div>
