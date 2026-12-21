# Feuille de route : R2 pour Windows 11

[🇬🇧 English](ROADMAP.md) · 🇫🇷 Français

**Objectif :** une application Windows 11 stable dans laquelle R2 gère les fichiers. Plan : [docs/PLAN-windows-app.md](docs/PLAN-windows-app.md) (en anglais).

**Contraintes :** fichier du modèle sous 10 Go, le local d’abord, un comportement calme.

<img src="docs/assets/divider.svg" alt="" width="100%">

## Fait

- [x] Réécriture en C# / .NET 10 : liaison avec le modèle, moteur de fichiers avec journal et annulation, permissions, écran de première utilisation
- [x] Transcription vocale locale, un clic pour parler et un clic pour envoyer
- [x] Fiabilité : aucune action annoncée sans avoir été faite ; banc avec des phrases réelles
- [x] Copies de dossiers planifiées et parallèles
- [x] Refonte de l’interface : conversation, en-tête et pied, tiroir, fenêtres internes, cartes déplaçables, contour d’humeur
- [x] Pilotage de Spotify par les commandes multimédia de Windows, mini lecteur, contour au rythme de la musique

<img src="docs/assets/divider.svg" alt="" width="100%">

## À suivre

- [ ] Humeur : R2 semble rester sur « curieux »
- [ ] Explorateur : revoir la recherche, l’aperçu et le travail avec R2 ; essayer sur clé USB et disque réseau
- [ ] Rendre visible ce qui est codé : bilan du jour, surveillance de dossier, sauvegarde ZIP, sélection de l’explorateur transmise au modèle, habitudes apprises
- [ ] Langage courant : contexte, noms approximatifs, mots de l’utilisateur
- [ ] Outils chargés selon le contexte, avec un banc de phrases par groupe

<img src="docs/assets/divider.svg" alt="" width="100%">

## Plus tard

- [ ] Ouvrir des programmes, lancer des commandes, terminal (une permission chacun, décochée par défaut)
- [ ] Mail en lecture seule
- [ ] Accès GitHub encadré
- [ ] Automatisations et mémoire
- [ ] Réactions de R2 aux événements de Windows
- [ ] Installateur essayé sur un PC vierge
- [ ] Usage du web dans le navigateur

---

Branches: `feat/*` → `dev/integration` → `main`.
