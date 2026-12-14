<div align="center">

# R2-D2

### *Un droïde astromécano local pour ton PC Windows.*

**Bips. Sous-titres. Lore. Fichiers. 100 % hors ligne.**

[![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-0a0d18?style=for-the-badge&logo=windows&logoColor=6fd8ff)](#-matériel)
[![Node.js](https://img.shields.io/badge/Node.js-LTS-0a0d18?style=for-the-badge&logo=nodedotjs&logoColor=ffe066)](https://nodejs.org)
[![LM Studio](https://img.shields.io/badge/LM%20Studio-IA%20locale-0a0d18?style=for-the-badge&logoColor=6fd8ff)](https://lmstudio.ai)
[![Modèle](https://img.shields.io/badge/Ministral%203-14B%20Q5__K__M-0a0d18?style=for-the-badge&logoColor=ffe066)](https://huggingface.co/mistralai/Ministral-3-14B-Instruct-2512-GGUF)
[![Hors ligne](https://img.shields.io/badge/Cloud-aucun-0a0d18?style=for-the-badge&logoColor=6fd8ff)](#-vie-privée)
[![Licence](https://img.shields.io/badge/Licence-MIT-0a0d18?style=for-the-badge&logoColor=ffe066)](LICENSE)

[🇬🇧 English](README.md) · 🇫🇷 Français

</div>

---

> *Il y a bien longtemps, sur un bureau très, très lointain…*
> Un petit droïde bleu et blanc s'est réveillé dans un PC Windows. Il ne parle pas le basic : il **bipe**.
> Heureusement, son module de traduction affiche chaque mot en **sous-titres jaunes**.

---

## ✦ Ce que fait R2

| | |
|---|---|
| 🔊 **Parle comme R2** | Chaque réponse est une suite de bips, sifflets et grognements synthétisés (Web Audio, aucun son de film). Le sous-titre apparaît mot par mot, calé sur les bips. |
| 🌌 **Connaît la galaxie** | Une copie locale du Star Wars Wiki en français (~35 000 pages) est consultée à chaque question. Si ce n'est pas dans les archives, R2 répond « Rien dans la base de données » au lieu d'inventer. |
| 🗂️ **Gère tes fichiers** | Liste, lit et cherche sur tous les lecteurs (clés USB comprises, annoncées au branchement). Écrit, déplace et renomme **uniquement** dans un dossier autorisé. Supprime **uniquement** vers la Corbeille, **après ton clic sur OK**. |
| 🎙️ **Écoute** | Clique sur le micro, parle : R2 répond après 2,5 s de silence. L'écoute se coupe seule au bout de 15 s. |
| 🧠 **Tourne chez toi** | Le modèle d'IA tourne sur ta carte graphique via LM Studio. Pas de clé API, pas d'abonnement, pas de cloud. |
| 🏆 **Cache des secrets** | Des succès, un quiz de 10 questions… et le nom de son créateur, écrit en glyphes de droïde tant que tu ne l'as pas mérité. |

## ✦ Caractère

R2 est **loyal, têtu, courageux et malicieux**. Chaleureux et complice avec toi (tu es son ami, pas C-3PO), taquin par petites touches, vraiment insolent seulement avec l'Empire. Il ne sort jamais du personnage, ne parle jamais comme un assistant, et son humeur se voit à l'écran : pas de didascalies dans les sous-titres.

## ✦ Matériel

| | Minimum | Conseillé (testé) |
|---|---|---|
| Système | Windows 10 64 bits | Windows 11 |
| Carte graphique | n'importe laquelle (repli processeur, lent) | 12 à 16 Go de VRAM, testé sur **AMD RX 7900 GRE 16 Go** |
| Mémoire | 16 Go | 32 Go |
| Disque | 15 Go libres | SSD |
| Vitesse | — | ~16 jetons/s, premier mot en ~0,4 s |

## ✦ Installation, une seule commande

```powershell
git clone https://github.com/ToXY0392/R2-D2.git
cd R2-D2
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

L'installeur fait tout (et peut être relancé sans risque) :
Node.js → LM Studio → modèle Ministral 3 14B (9,6 Go) → zone d'écriture → interface → encyclopédie (~20 min) → `R2.exe` + raccourci **R2-D2** sur le Bureau et dans le menu Démarrer.

Options : `-WriteRoot "D:\MonDossier"` · `-SkipEncyclo` · `-SkipModel`

> 🤖 **Tu passes par un agent d'IA ?** Donne-lui l'adresse de ce dépôt et dis « installe-le ». Tout ce dont il a besoin est dans [AGENTS.md](AGENTS.md).

## ✦ Utilisation

Double-clique sur **R2-D2**. Touche le point qui pulse pour le réveiller.

- ⌨️ **Écrire** : le bouton écran, ou tape directement.
- 🎙️ **Parler** : le bouton micro.
- 🤖 **Centre de contrôle** : l'icône R2, en haut à gauche.
  **R2** (nom, volume, succès) · **Fichiers** (mini Explorateur) · **Puce** (état du modèle, vitesse, encyclopédie) · **Système** (autorisations, démarrage avec Windows).

## ✦ Autorisations

Rien ne se fait sans une case cochée dans **Système → Autorisations** :

| Autorisation | Par défaut | Ce qu'elle permet |
|---|---|---|
| Lire | ✅ | Lister, lire, chercher sur tous les lecteurs |
| Écrire | ✅ | Créer, écrire, déplacer, seulement dans la zone d'écriture |
| Corbeille | ⬜ | Mettre à la Corbeille, **validé à l'écran à chaque fois** |
| Encyclopédie | ✅ | Mise à jour hebdomadaire du wiki, en lecture seule |

## ✦ Vie privée

Tes conversations, tes fichiers et le modèle restent sur ton PC. Seuls échanges réseau : le téléchargement unique du modèle, et les mises à jour de l'encyclopédie (si tu les autorises).

## ✦ Architecture

```
index.html          le droïde : interface, bips, sous-titres, quiz, tiroir
local/server.js     le pont (port 8787) : LM Studio en streaming, outils, autorisations
local/encyclo.js    les archives : téléchargement du wiki, mises à jour, recherche BM25
local/build.js      fabrique local/index.html à partir d'index.html
local/exe/          lanceur R2.exe (C#), icône, raccourcis
install.ps1         installation complète
```

## ✦ Documentation

[CAHIER_DES_CHARGES.md](CAHIER_DES_CHARGES.md) : cahier des charges · [SKILLS.md](SKILLS.md) : ce que R2 sait faire · [ROADMAP.fr.md](ROADMAP.fr.md) : où il va · [AGENTS.md](AGENTS.md) : pour les agents d'IA

## ✦ Branches

`main` stable · `dev/integration` intégration · `feat/design` travail en cours

---

<sub>Projet de fan non officiel et non commercial. Star Wars et R2-D2 sont des marques de Lucasfilm Ltd. Aucun logo, musique, son de film ni visuel Star Wars n'est inclus : tous les sons sont synthétisés. Contenu de l'encyclopédie : [Star Wars Wiki FR](https://starwars.fandom.com/fr), licence CC BY-SA 3.0, téléchargé à l'installation. Modèle : Ministral 3 de Mistral AI, Apache 2.0.</sub>

<div align="center"><b>Que la Force soit avec toi.</b> 🔵⚪</div>
