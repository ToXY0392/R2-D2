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
- [x] Table d’alias VF/VO : 265 titres du wiki, 690 variantes (#36)
- [ ] Meilleure recherche : découpage par section (#35), reclassement (#37)
- [x] Lire PDF, Word, Excel (extraction de texte, en local, processus isolé) (#9)
- [ ] Copier clé USB ↔ PC avec progression et validation
- [x] Retrouver la mémoire de conversation après rechargement (#11)
- [ ] Mémoire complète en local : résumés, profil utilisateur avec oubli explicite, séparation stricte avec l’encyclopédie (#57)
- [x] Sécurité : la zone d’écriture résout les vrais chemins (jonctions, casse, réseau) (#32)
- [x] Relance automatique de LM Studio, autorisation `relance` (#33)
- [x] Tests de contrat du pont + tests automatiques sous Windows (#34)
- [ ] Test du micro en vrai, réglage de la détection de silence

## Phase 2 — *Le Mécano* (bases de l'automatisation)
- [ ] `lancer_programme` : lancer une liste d'applis autorisées (autorisation `lancer`)
- [ ] `tache_planifiee` : créer, lister, supprimer des tâches planifiées Windows pour les routines de R2 (autorisation `planifier`)
- [ ] Surveillance de dossier : tri automatique de Téléchargements par type ou date, avec aperçu à blanc d'abord
- [x] Recherche de doublons, rapport en lecture seule (#16)
- [ ] Doublons → Corbeille avec une seule validation groupée (#42)
- [x] Éditeur de règles dans le tiroir : règles enregistrées, pas encore exécutées (#17)
- [ ] Règles appliquées par la surveillance de dossier (#15)

## Phase 3 — *La Sentinelle* (conscience du système)
- [x] Santé du système dans Puce : processeur, mémoire, disques (#18)
- [ ] Santé : températures, applis au démarrage, R2 prévient avant les ennuis
- [x] Notifications Windows signées R2, autorisation `notifications` (#19)
- [ ] Icône dans la barre des tâches, raccourci clavier global, démarrage avec Windows (au choix) : coque Tauri (#43)
- [ ] Recherches web en lecture seule (météo, actualités) derrière l'autorisation `internet`
- [ ] Routine de sauvegarde : compresser un dossier choisi vers la clé USB à son branchement

## Phase 4 — *Le Copilote* (automatisation complète)
- [ ] Routines à la voix : « R2, mode travail » (ouvrir les applis, couper les notifications, ranger le Bureau)
- [ ] Rapport du jour : ce que R2 a rangé, nettoyé, sauvegardé, et ce qui t'attend
- [ ] Habitudes apprises : R2 propose de nouvelles règles à partir du journal ; tu valides une fois
- [ ] Dossier de compétences : on dépose un `skill.js` + une autorisation, R2 l'apprend
- [ ] Modèle plus gros ou plusieurs modèles selon la tâche, si le matériel le permet

## Phase 5 — *Le Retour du droïde* (finitions et partage)
- [ ] Installeur (MSI), mise à jour automatique depuis les versions GitHub (#28)
- [x] Interface en anglais en option (#29)
- [x] Accessibilité, affichage petit écran (#30)
- [ ] Thèmes (toujours jaune et bleu) (#59)
- [x] Mini-jeu de réflexes + 2 succès (#31)

## Piste design — *L'Holocron* (Storybook complet) (#63)
- [ ] S0 Découper l'interface d'`index.html` en modules JavaScript / Web Components, sans changement visible, un seul fichier généré conservé
- [ ] S1 Storybook (`@storybook/html-vite`) dans `storybook/`, pour le développement seulement, jamais livré dans l'appli
- [ ] S2 Une histoire pour chaque composant et chaque état : humeurs, sous-titres, écoute, onglets du tiroir, fenêtre de validation, succès, FR/EN, thèmes, petit écran
- [ ] S3 Tests d'interaction, d'accessibilité et visuels, lancés automatiquement sur GitHub
- [ ] S4 Documentation du design (jaune et bleu, typographie, animations, sons synthétisés) publiée sur GitHub Pages

---

Branches : on travaille dans `feat/*` → fusion dans `dev/integration` → test → `main`.
