# Cahier des charges — R2-D2

[🇬🇧 English](SPECIFICATIONS.md) · 🇫🇷 Français

> Version 1.0 · 14/12/2026 · Projet de fan non officiel · Langue du produit : français

> **Architecture visée :** C# / .NET 10, WPF, modèle local sous 10 Go. Les sections ci-dessous décrivent le brouillon actuel sauf mention contraire ; voir [le plan](docs/PLAN-windows-app.md).

## 1. Contexte et objectif

R2-D2 est un assistant **local** pour Windows qui prend l'apparence et le caractère du droïde de Star Wars.
**Objectif final :** un **gestionnaire par-dessus Windows**, entièrement automatisé (ranger, surveiller, lancer, sauvegarder, prévenir), piloté à la voix ou au clavier, sans cloud, et où l'utilisateur garde le contrôle de chaque pouvoir.

## 2. Utilisateurs

| Profil | Besoin |
|---|---|
| Propriétaire du PC | Discuter avec R2, déléguer les tâches de fichiers et la routine Windows |
| Fan de Star Wars | Poser des questions fiables sur l'univers, jouer (quiz, succès) |
| Agent d'IA (ChatGPT, Copilot, Claude…) | Installer et faire évoluer le projet à partir du seul nom du dépôt |

## 3. Périmètre

**Inclus :** application Windows locale, IA locale, encyclopédie locale, outils fichiers, automatisations (selon la feuille de route), installeur.
**Exclus :** service en ligne, comptes utilisateurs, données envoyées à un tiers, contenu protégé de Star Wars (logos, musique, sons de film, visuels, générique déroulant), voix de C-3PO ou imitation de voix réelle, vaisseaux et explosions dans les visuels.

## 4. Exigences fonctionnelles

### 4.1 Dialogue
| Réf. | Exigence | État |
|---|---|---|
| F1 | R2 répond en bips synthétisés ; le sens est donné par un sous-titre jaune en français | ✅ |
| F2 | Le sous-titre apparaît mot par mot, synchronisé sur la durée des bips | ✅ |
| F3 | Humeurs calmes (joie, fier, curieux, triste, chuchote) rendues par l’onde et le son | ✅ |
| F4 | Aucune didascalie ni indication de ton dans les sous-titres | ✅ |
| F5 | Saisie clavier ; écoute continue via le bouton casque, chaque phrase envoyée après 2,5 s de silence | ✅ |
| F6 | Une seule conversation continue, conservée entre les sessions | ⚠️ restauration à corriger |
| F7 | Calme et concis, pas de questions spontanées, Star Wars seulement à la demande | ✅ |

### 4.2 Connaissance de l'univers
| Réf. | Exigence | État |
|---|---|---|
| C1 | Encyclopédie locale consultée pour les questions Star Wars | ✅ |
| C2 | Si l'information est absente ou douteuse : « Rien dans la base de données », jamais d'invention | ✅ |
| C3 | Mise à jour hebdomadaire incrémentale, désactivable | ✅ |
| C4 | Banc d'essai de 30 questions : ≥ 90 % de bonnes réponses, 0 nom inventé | ⏳ Phase 1 |

### 4.3 Fichiers et système
| Réf. | Exigence | État |
|---|---|---|
| S1 | Lecture, liste et recherche sur tous les lecteurs présents (clés USB comprises) | ✅ |
| S2 | Écrire, créer, déplacer, renommer dans les dossiers utilisateur (hors AppData et dossiers cachés), `C:\Dev` et les autres lecteurs | ✅ |
| S3 | Suppression **uniquement** vers la Corbeille, **après validation à l'écran à chaque fois** | ✅ |
| S4 | Annonce des clés USB branchées / retirées | ✅ |
| S5 | Mini Explorateur (accès rapide, lecteurs, aperçu, ouvrir, « demander à R2 ») | ✅ |
| S6 | Journal de toutes les actions | ✅ |
| S7 | Lire PDF / Word / Excel ✅ ; copier fichiers et dossiers ⏳ | ⏳ |
| S8 | Lancer des programmes, tâches planifiées, surveillance et tri de dossiers, doublons | ⏳ Phase 2 |
| S9 | Santé du système, notifications Windows, icône de barre des tâches, web en lecture seule | ⏳ Phase 3 |
| S10 | Routines vocales, rapport quotidien, règles apprises, compétences enfichables | ⏳ Phase 4 |

### 4.4 Interface
| Réf. | Exigence | État |
|---|---|---|
| U1 | Couleurs : jaune (#ffe066) et bleu holo (#6fd8ff) sur fond spatial sombre | ✅ |
| U2 | Lisible sur tous les écrans, du 1280×800 au 2560×1440 (mise à l'échelle) | ✅ |
| U3 | Centre de contrôle en tiroir (bouton silhouette R2), qui décale la conversation, ouverture animée façon hologramme | ✅ |
| U4 | Onglets : R2 (nom, volume, succès), Fichiers, Puce (état du modèle), Système (autorisations, démarrage) | ✅ |
| U5 | Succès : « Le créateur » (quiz de 10 questions), compteur X / Y ; d'autres mini-jeux à venir | ✅ / ⏳ |
| U6 | Respect de « réduire les animations » de Windows | ✅ |

## 5. Exigences non fonctionnelles

| Réf. | Exigence | Cible |
|---|---|---|
| N1 | 100 % local, aucune clé API, aucun abonnement | ✅ |
| N2 | Premier mot affiché | < 1,5 s (mesuré ~0,4 s) |
| N3 | Débit du modèle | ≥ 12 jetons/s sur GPU 16 Go (mesuré ~16) |
| N4 | Recherche encyclopédie | < 50 ms (mesuré 1 à 10 ms) |
| N5 | Matériel minimum | Windows 10 x64, 16 Go RAM, 15 Go libres ; conseillé GPU 12–16 Go VRAM |
| N6 | Installation | Une commande (`install.ps1`), relançable, réalisable par un agent d'IA seul |
| N7 | Réseau | Seulement : téléchargement du modèle, mises à jour de l'encyclopédie (≤ 1 requête/s) |

## 6. Sécurité et autorisations

- Chaque pouvoir correspond à une **autorisation** cochée par l'utilisateur dans Système → Autorisations ; un outil non autorisé n'est même pas proposé au modèle.
- Toute nouvelle autorisation est **décochée par défaut**.
- Toute action destructrice passe par une **validation à l'écran** ; la suppression va toujours à la Corbeille.
- Aucun mot de passe, jeton ou clé n'est saisi, stocké ni publié.
- Les données personnelles (profil du navigateur, réglages, encyclopédie, exécutable) ne sont jamais versionnées.

## 7. Architecture technique

| Brique | Technologie |
|---|---|
| Interface | `index.html` (HTML/CSS/JS, Web Audio, reconnaissance vocale du navigateur) |
| Fenêtre | `R2.exe` (C#) → Chrome en mode application (Edge en secours) |
| Pont | `local/server.js` (Node.js, port 8787) |
| IA | LM Studio (API compatible OpenAI, port 1234) + Ministral 3 14B Instruct Q5_K_M |
| Encyclopédie | `local/encyclo.js` (API MediaWiki, recherche BM25) |
| Installation | `install.ps1` (winget, curl, csc) |

## 8. Livrables

- Dépôt public GitHub `ToXY0392/R2-D2` : code, installeur, README anglais et français, `AGENTS.md`, `SKILLS.md`, feuille de route EN/FR, ce cahier des charges, compétences pour agents (`.claude/skills/`).
- Branches : `main` (stable) ← `dev/integration` (intégration) ← `feat/*` (travail en cours, ex. `feat/design`).

## 9. Critères de recette (par phase)

1. `install.ps1` s'exécute sans erreur sur une machine neuve, puis une seconde fois sans rien casser.
2. `/api/status` indique LM Studio en ligne et le modèle chargé.
3. Banc d'essai lore au niveau cible (C4).
4. Chaque nouvel outil : autorisation dédiée, journalisation, validation si destructif, test manuel dans l'appli.
5. Vérification visuelle en 1280×800 et en 2560×1440.

## 10. Planning

Voir [ROADMAP.fr.md](ROADMAP.fr.md).

## 11. Contraintes légales

Projet de fan non commercial. Star Wars et R2-D2 sont des marques de Lucasfilm Ltd. Encyclopédie : Star Wars Wiki FR, CC BY-SA 3.0, non redistribuée. Modèle : Mistral AI, Apache 2.0. Code : MIT.
