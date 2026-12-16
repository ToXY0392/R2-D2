# Feuille de route — R2 pour Windows 11

[🇬🇧 English](ROADMAP.md) · 🇫🇷 Français

**Objectif :** une **application Windows 11 stable** où R2 gère tes fichiers. Plan : [docs/PLAN-windows-app.md](docs/PLAN-windows-app.md) (en anglais).

**Contraintes :** fichier du modèle sous 10 Go · le local d'abord · R2 garde son visuel, ses bips et son comportement calme.

## Maintenant — Réécriture en C# (.NET 10, WPF)

- [ ] Étape 0 — Essayer Qwen 3.5 9B sur l'application actuelle (secours : Granite 4.2 8B)
- [x] Étape 1 — Moteur de fichiers sans IA, avec journal et annulation ([app/](app/README.md))
- [ ] Étape 2 — Connexion au modèle, 9 sur 10 au banc de phrases
- [ ] Étape 3 — Fenêtre Windows 11 avec le visuel, les bips et les sous-titres de R2
- [ ] Étape 4 — Transcription vocale locale
- [ ] Étape 5 — Installeur pour un PC neuf
- [ ] Étude — Bases de sons de R2 : les licences d'abord, aucun téléchargement pour l'instant

## Brouillon (JavaScript) — seulement les corrections bloquantes

- [x] Lire, créer, déplacer, renommer, copier ; Corbeille avec validation
- [x] Journal conservé, bouton nouvelle conversation, banc de phrases (7/10)

## Plus tard

- Terminal intégré avec un mode administrateur (#105)

Automatisations (#13, #14, #15, #23, #24), Spotify léger (#83), Internet dans ton navigateur (#84), thèmes (#59), lore (#7, #35, #37), mémoire (#57).

---

Branches : `feat/*` → `dev/integration` → test → `main`.
