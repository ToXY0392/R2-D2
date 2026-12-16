# Feuille de route — R2, gestionnaire de fichiers pour Windows

[🇬🇧 English](ROADMAP.md) · 🇫🇷 Français

**Objectif actuel :** une **version stable** de R2 comme gestionnaire de fichiers du bureau : tu demandes, il copie, déplace, renomme et met à la Corbeille, en temps réel. Le reste attend.

**Contrainte :** le fichier du modèle reste sous 10 Go, pour que R2 tourne sur beaucoup d’ordinateurs.

**« Stable » veut dire**
1. Lister, chercher, créer, copier, déplacer, renommer et mettre à la Corbeille fichiers et dossiers.
2. R2 fait vraiment ce qu'il annonce : au moins 9 réussites sur 10 sur une liste de phrases courantes.
3. Toute suppression va à la Corbeille, après ta validation à l'écran.
4. Un journal des actions conservé après redémarrage.

---

## Maintenant — Gestionnaire de fichiers stable

- [x] Lister, chercher et lire sur tous les lecteurs, dossiers utilisateur compris
- [x] Créer, écrire, déplacer et renommer dans les dossiers utilisateur, `C:\Dev` et les autres lecteurs, sans validation
- [x] Corbeille avec validation à l'écran
- [x] Assistant calme : pas de questions spontanées, pas de Star Wars sans demande
- [x] `R2.exe` ouvre R2 dans sa propre fenêtre Chrome
- [x] Copier des fichiers et des dossiers (#74)
- [x] Bouton « nouvelle conversation »
- [ ] Comparaison de modèles sous 10 Go : Qwen 3.5 9B et Granite 4.2 8B face au Ministral 3 14B actuel (#87)
- [ ] Actions fiables : relance quand R2 annonce une action sans la faire
- [x] Banc d'essai de phrases courantes (7/10 le 2026-12-16, objectif 9/10)
- [x] Journal des actions conservé (#77)
- [ ] Validation manuelle sur le vrai PC (voix, fenêtre de validation, clé USB)

## Plus tard — Automatisations

Seulement quand le gestionnaire est stable : surveillance et tri de dossiers (#15), tâches planifiées (#14), lancement de programmes (#13), routines et rapport quotidien (#23, #24).

## Plus tard — Intégrations

- Intégration Spotify légère (#83)
- Utilisation autonome d’Internet dans le navigateur de ton choix, comme Chrome (#84)

## Plus tard — Le reste

Coque native Tauri et installeur MSI (fusionnés, pas encore validés), thèmes (#59), transcription locale (#44), précision du lore (#7, #35, #37), mémoire (#57), Storybook (#63), cœur Rust (#45 à #47).

---

Branches : `feat/*` → `dev/integration` → test → `main`.
