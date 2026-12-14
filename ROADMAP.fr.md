# Feuille de route — du droïde au copilote de Windows

[🇬🇧 English](ROADMAP.md) · 🇫🇷 Français

**Destination :** R2 devient un **gestionnaire par-dessus Windows** : il surveille, range, lance, nettoie et fait son rapport, **entièrement automatisé**, tout en gardant chaque pouvoir derrière une autorisation que tu coches, et chaque action destructrice derrière ton OK.

**Principes à chaque phase**
- Un nouveau pouvoir = un outil + une autorisation (décochée par défaut) + une ligne de journal.
- Destructif = validation à l'écran. Suppression = Corbeille.
- Le local d'abord. Le réseau seulement via une autorisation explicite.
- Chaque phase se termine par un banc d'essai et une version sur `main`.

---

## Phase 0 — *Un nouvel espoir* ✅ (fait)
- [x] Bips, sous-titres calés sur les bips, humeurs, sans didascalies
- [x] IA locale (LM Studio + Ministral 3 14B), streaming, premier mot en ~0,4 s
- [x] Outils fichiers : lecture de tous les lecteurs, écriture dans une zone, Corbeille avec validation
- [x] Panneau d'autorisations, journal, annonces USB, mini Explorateur
- [x] Encyclopédie locale (35 000 pages) + garde-fou + mise à jour hebdomadaire
- [x] Installeur en une commande, `R2.exe`, raccourcis, documentation prête pour les agents

## Phase 1 — *Les Archives* (fiabilité)
- [ ] Banc d'essai lore de 30 questions, objectif ≥ 90 % justes, 0 nom inventé
- [ ] Meilleure recherche : découpage par section, alias (noms VF/VO), reclassement
- [ ] Lire PDF, Word, Excel (extraction de texte, en local)
- [ ] Copier clé USB ↔ PC avec progression et validation
- [ ] Retrouver la mémoire de conversation après rechargement
- [ ] Test du micro en vrai, réglage de la détection de silence

## Phase 2 — *Le Mécano* (bases de l'automatisation)
- [ ] `lancer_programme` : lancer une liste d'applis autorisées (autorisation `lancer`)
- [ ] `tache_planifiee` : créer, lister, supprimer des tâches planifiées Windows pour les routines de R2 (autorisation `planifier`)
- [ ] Surveillance de dossier : tri automatique de Téléchargements par type ou date, avec aperçu à blanc d'abord
- [ ] Recherche de doublons → Corbeille avec une seule validation groupée
- [ ] Éditeur de règles dans le tiroir (« si un PDF arrive dans Téléchargements → Documents\PDF »)

## Phase 3 — *La Sentinelle* (conscience du système)
- [ ] Santé du système : espace disque, mémoire, températures processeur et carte graphique, applis au démarrage. R2 prévient avant les ennuis
- [ ] Notifications Windows signées R2 (avec bips)
- [ ] Icône dans la barre des tâches, raccourci clavier global, démarrage avec Windows (au choix)
- [ ] Recherches web en lecture seule (météo, actualités) derrière l'autorisation `internet`
- [ ] Routine de sauvegarde : compresser un dossier choisi vers la clé USB à son branchement

## Phase 4 — *Le Copilote* (automatisation complète)
- [ ] Routines à la voix : « R2, mode travail » (ouvrir les applis, couper les notifications, ranger le Bureau)
- [ ] Rapport du jour : ce que R2 a rangé, nettoyé, sauvegardé, et ce qui t'attend
- [ ] Habitudes apprises : R2 propose de nouvelles règles à partir du journal ; tu valides une fois
- [ ] Dossier de compétences : on dépose un `skill.js` + une autorisation, R2 l'apprend
- [ ] Modèle plus gros ou plusieurs modèles selon la tâche, si le matériel le permet

## Phase 5 — *Le Retour du droïde* (finitions et partage)
- [ ] Installeur signé (MSIX/winget), mise à jour automatique depuis les versions GitHub
- [ ] Interface en anglais en option
- [ ] Accessibilité, affichage petit écran, thèmes (toujours jaune et bleu)
- [ ] Plus de succès et de mini-jeux

---

Branches : on travaille dans `feat/*` → fusion dans `dev/integration` → test → `main`.
