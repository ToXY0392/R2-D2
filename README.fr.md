<div align="center">

<img src="docs/assets/title.fr.svg" alt="R2-D2 — un droïde astromécano local pour ton PC Windows" width="640">

![Windows](https://img.shields.io/badge/Windows%2011-0a0d18?style=for-the-badge&logoColor=6fd8ff)
![CSharp](https://img.shields.io/badge/C%23-.NET%2010-0a0d18?style=for-the-badge&logoColor=ffe066)
![Model](https://img.shields.io/badge/Ministral%203-14B-0a0d18?style=for-the-badge&logoColor=6fd8ff)
![Status](https://img.shields.io/badge/statut-en%20d%C3%A9veloppement-0a0d18?style=for-the-badge&logoColor=ffe066)
![License](https://img.shields.io/badge/License-MIT-0a0d18?style=for-the-badge&logoColor=ffe066)

[🇬🇧 English](README.md) · 🇫🇷 Français

</div>

---

**Pilote tes fichiers Windows en langage courant, avec un modèle qui tourne sur ton propre PC.**

`C# / .NET 10` · `WPF` · `LLM local avec appel d’outils` · `sans cloud ni clé API`

*« Copie le dossier factures sur ma clé USB »* → le modèle choisit l’opération → l’application trouve les vrais chemins → elle agit et le journalise.

| Architecture visée | |
|---|---|
| **Inférence** | Ministral 3 14B servi en local par LM Studio, sous 10 Go |
| **Exécution** | Le modèle choisit seulement les outils ; les chemins sont résolus par le code, jamais devinés |
| **Sécurité** | Dossiers autorisés, aucun écrasement silencieux, suppression confirmée vers la Corbeille, journal avec annulation |
| **Interface** | Fenêtre Windows 11, voix et clavier, bips synthétisés de R2 |

*En développement. Un brouillon fonctionnel en JavaScript est dans ce dépôt.*

---

## ✦ Ce que R2 devient

Une **application Windows 11 en C#** où un petit droïde **gère tes fichiers** : tu demandes, il copie, déplace, renomme et met à la Corbeille. Tout reste sur ton PC.

> **Statut : commencé.** Le moteur de fichiers existe ([app/](app/README.md)) ; la connexion au modèle fonctionne en console ; pas encore de fenêtre. Le dépôt contient aussi un [brouillon](#-le-brouillon-actuel) fonctionnel en JavaScript.

- 🗂️ **Fichiers** — le modèle te comprend ; l’application trouve les vrais fichiers et agit. La suppression va à la Corbeille après ton OK, et les changements sont journalisés.
- 🔊 **Toujours R2** — bips synthétisés, sous-titres en français, jaune et bleu holo, comportement calme.
- 🔒 **Local** — sans compte ni clé API ; fichier du modèle sous 10 Go.

## ✦ Où on en est

| Étape | Contenu |
|---|---|
| 0 | Essai du modèle : Ministral 3 14B conservé |
| 1 | Moteur de fichiers en C#, avec journal et annulation |
| 2 | Connexion au modèle : au moins 9 phrases sur 10 |
| 3 | Fenêtre Windows 11 avec le visuel et les bips de R2 |
| 4 | Transcription vocale locale |
| 5 | Installeur pour un PC neuf |

Les étapes 1 et 2 sont faites. Détails : [plan](docs/PLAN-windows-app.md) (en anglais) · [roadmap](ROADMAP.fr.md) · [cahier des charges](SPECIFICATIONS.fr.md).

## ✦ Le brouillon actuel

Une application Node.js et HTML qui utilise LM Studio avec Ministral 3 14B. Elle ne reçoit plus que les corrections bloquantes. Limite connue : 10 réussites sur 10 sur les phrases de fichiers qui ont servi au réglage ; les autres formulations ne sont pas mesurées.

```powershell
git clone https://github.com/ToXY0392/R2-D2.git
cd R2-D2
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

L’installeur télécharge Node.js, LM Studio, le modèle (9,6 Go) et une encyclopédie Star Wars. Options : `-SkipEncyclo`, `-SkipModel`, `-WriteRoot "D:\MonDossier"`.

⚠️ Le brouillon déplace, renomme et copie dans tes dossiers, `C:\Dev` et les autres lecteurs **sans demander**. Une demande mal comprise peut placer un fichier au mauvais endroit.

## ✦ Documentation

[AGENTS.md](AGENTS.md) pour les agents IA · [SKILLS.md](SKILLS.md) ce que sait faire le brouillon · [STATUS_REPORT.md](STATUS_REPORT.md) état actuel

---

<sub>Projet de fan non officiel et non commercial. Star Wars et R2-D2 sont des marques de Lucasfilm Ltd. Aucun logo, musique, son ou image des films n’est inclus : tous les sons sont synthétisés. Le brouillon télécharge du contenu du [Star Wars Wiki FR](https://starwars.fandom.com/fr) (CC BY-SA 3.0).</sub>

<div align="center"><b>Que la Force soit avec toi.</b> 🔵⚪</div>
