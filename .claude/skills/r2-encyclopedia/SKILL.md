---
name: r2-encyclopedia
description: Download, update, search or tune R2's local Star Wars encyclopedia (French Star Wars Wiki, BM25). Use when R2 invents lore, when the encyclopedia is empty or stale, or when tuning relevance.
---

# R2 encyclopedia

- Code: `local/encyclo.js`. Data: `local/encyclo/pages.jsonl` (~35 000 pages, ~40 MB, git-ignored).
- Full download (≈ 20 min, 1 request/s, polite): `node local/encyclo.js --full`
- Incremental update (recent changes only): `node local/encyclo.js --update` — also automatic weekly in the bridge when the **encyclo** permission is ticked.
- Try a search: `node local/encyclo.js "bataille de Hoth"`
- Injection: `local/server.js` appends the best passages to the last user message, keeping hits with `score >= max(8, top*0.45)`, plus the rule « Rien dans la base de données » when unsure.
- Tuning: stop-words in `STOP`, title bonus in `search()`, threshold in server.js. Re-test the traps: an invented name (e.g. "Talvor Neskaan") must give no hit.
- Source licence: CC BY-SA 3.0 (starwars.fandom.com/fr). Do not redistribute the data in the repo. Never bypass the site's Cloudflare challenge; use `api.php` only.
