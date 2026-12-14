// R2 local encyclopedia: text copy of the French Star Wars Wiki (Fandom, CC BY-SA),
// full-text search (BM25) and updates from recent changes.
// Command line:  node encyclo.js --full       (full download, ~20 min)
//                node encyclo.js --update     (changes since last time)
//                node encyclo.js "question"   (test a search)
const fs = require('fs'), path = require('path');

const API = 'https://starwars.fandom.com/fr/api.php';
const UA = 'R2-local-encyclo/1.0 (copie personnelle hors ligne)';
const DIR = process.env.R2_ENCYCLO_DIR || path.join(__dirname, 'encyclo');
const PAGES = path.join(DIR, 'pages.jsonl');
const META = path.join(DIR, 'meta.json');
const PAUSE = 1000; // one request per second, to stay polite

const sleep = ms => new Promise(r => setTimeout(r, ms));
async function get(params) {
  const u = API + '?' + new URLSearchParams({ format: 'json', formatversion: '2', maxlag: '5', ...params });
  for (let i = 0; i < 5; i++) {
    try {
      const r = await fetch(u, { headers: { 'User-Agent': UA } });
      if (r.ok) { const j = await r.json(); if (!j.error) return j; if (j.error.code !== 'maxlag') throw new Error(j.error.info); }
    } catch (e) { if (i === 4) throw e; }
    await sleep(5000 * (i + 1));
  }
  throw new Error('API injoignable');
}

// ---------- Wikitext -> readable text ----------
const STOP_SECTIONS = /^==\s*(Apparitions?|Sources|Notes et références|Notes|Références|Liens externes|Voir aussi|Galerie|Coulisses|Non canon|Apparitions non canon)\s*==/im;
function stripTemplates(t) {
  // Infobox: keep "Key : value"; other templates are removed (innermost first)
  let prev;
  do {
    prev = t;
    t = t.replace(/\{\{([^{}]*)\}\}/g, (m, inner) => {
      const name = inner.split('|')[0].trim();
      if (/^infobox/i.test(name)) {
        return '\n' + inner.split('\n|').slice(1).map(p => { const k = p.indexOf('='); if (k < 0) return ''; const v = p.slice(k + 1).trim(); return v && !/^(image|alt|légende|type|nom)$/i.test(p.slice(0, k).trim()) ? p.slice(0, k).trim() + ' : ' + v.replace(/\n\*+/g, ' ; ').replace(/^\*+/, '') : ''; }).filter(Boolean).join('\n') + '\n';
      }
      if (/^(P|Pas canon|Tooltip)$/i.test(name)) { const parts = inner.split('|'); return parts[1] || ''; }
      return '';
    });
  } while (t !== prev);
  return t;
}
function clean(wt) {
  let t = wt.split(STOP_SECTIONS)[0];
  t = t.replace(/<!--[\s\S]*?-->/g, '').replace(/<ref[^>]*\/>/gi, '').replace(/<ref[^>]*>[\s\S]*?<\/ref>/gi, '');
  t = stripTemplates(t);
  t = t.replace(/\{\|[\s\S]*?\|\}/g, '');                                       // tables
  t = t.replace(/\[\[(?:Fichier|File|Image|Catégorie|Category)[^\]]*(?:\[\[[^\]]*\]\][^\]]*)*\]\]/gi, '');
  t = t.replace(/\[\[([^\]|]*)\|([^\]]*)\]\]/g, '$2').replace(/\[\[([^\]]*)\]\]/g, '$1');
  t = t.replace(/\[https?:[^\s\]]+ ?([^\]]*)\]/g, '$1');
  t = t.replace(/'{2,}/g, '').replace(/<[^>]+>/g, '').replace(/&nbsp;/g, ' ').replace(/&dagger;/g, '†');
  t = t.replace(/^=+\s*(.*?)\s*=+\s*$/gm, '\n$1 :');
  t = t.replace(/^[*#:;]+\s*/gm, '- ').replace(/[ \t]+/g, ' ').replace(/\n{3,}/g, '\n\n');
  return t.trim();
}

// ---------- Storage ----------
function load() {
  const map = new Map();
  if (!fs.existsSync(PAGES)) return map;
  for (const line of fs.readFileSync(PAGES, 'utf8').split('\n')) { if (!line) continue; try { const p = JSON.parse(line); map.set(p.title, p); } catch {} }
  return map;
}
function save(map) {
  fs.mkdirSync(DIR, { recursive: true });
  const tmp = PAGES + '.tmp';
  fs.writeFileSync(tmp, [...map.values()].map(p => JSON.stringify(p)).join('\n') + '\n');
  fs.renameSync(tmp, PAGES);
}
const meta = () => { try { return JSON.parse(fs.readFileSync(META, 'utf8')); } catch { return {}; } };
const setMeta = m => { fs.mkdirSync(DIR, { recursive: true }); fs.writeFileSync(META, JSON.stringify(m, null, 2)); };
const keep = p => p && p.revisions && p.revisions[0] && !p.missing;
const toPage = p => ({ title: p.title, ts: p.revisions[0].timestamp, text: clean(p.revisions[0].slots.main.content || '') });

// ---------- Full download ----------
async function fetchAll(log = console.log) {
  const map = load(); let cont = {}, n = 0; const t0 = new Date().toISOString();
  do {
    const j = await get({ action: 'query', generator: 'allpages', gapnamespace: '0', gapfilterredir: 'nonredirects', gaplimit: '50', prop: 'revisions', rvprop: 'content|timestamp', rvslots: 'main', ...cont });
    for (const p of (j.query && j.query.pages) || []) if (keep(p)) { const pg = toPage(p); if (pg.text.length > 80) map.set(pg.title, pg); n++; }
    cont = j.continue || null;
    if (n % 500 < 50) { log(`${n} pages…`); save(map); }
    await sleep(PAUSE);
  } while (cont);
  save(map); setMeta({ ...meta(), last: t0, full: t0, pages: map.size });
  log(`Terminé : ${map.size} fiches.`); return map.size;
}

// ---------- Update (pages changed since last time) ----------
async function update(log = console.log) {
  const m = meta(); if (!m.last) return fetchAll(log);
  const since = m.last, now = new Date().toISOString(), titles = new Set(); let cont = {};
  do {
    const j = await get({ action: 'query', list: 'recentchanges', rcnamespace: '0', rcend: since, rcstart: now, rcprop: 'title', rclimit: '500', rctype: 'edit|new', ...cont });
    for (const c of j.query.recentchanges) titles.add(c.title);
    cont = j.continue || null; await sleep(PAUSE);
  } while (cont);
  const map = load(), list = [...titles]; let changed = 0;
  for (let i = 0; i < list.length; i += 50) {
    const j = await get({ action: 'query', titles: list.slice(i, i + 50).join('|'), redirects: '1', prop: 'revisions', rvprop: 'content|timestamp', rvslots: 'main' });
    for (const p of j.query.pages || []) if (keep(p)) { const pg = toPage(p); if (pg.text.length > 80) { map.set(pg.title, pg); changed++; } }
    await sleep(PAUSE);
  }
  save(map); setMeta({ ...m, last: now, pages: map.size });
  log(`Mise à jour : ${changed} fiches modifiées ou ajoutées (${map.size} au total).`); index = null; return changed;
}

// ---------- Search (BM25 over chunks) ----------
const norm = s => s.toLowerCase().normalize('NFD').replace(/[̀-ͯ]/g, '');
const STOP = new Set('le la les un une des du de d l et ou en a au aux est sont qui que quoi dont ce cet cette ces il elle ils elles on je tu nous vous me te se sa son ses leur leurs dans sur par pour avec sans pas plus ne y c qu s n t m quel quelle quels quelles comment pourquoi quand ou combien raconte dis moi r2 explique parle peux veux sais connais salut bonjour coucou hello bonsoir merci ca va bien oui non ok super cool toi suis es etait fait faire tout tous rien encore deja alors bon'.split(' '));
const tok = s => norm(s).split(/[^a-z0-9]+/).filter(w => w.length > 1 && !STOP.has(w));
let index = null;
function build() {
  const pages = load(), docs = [], df = new Map(), post = new Map();
  for (const p of pages.values()) {
    const body = p.text.slice(0, 4000), parts = [];
    for (let i = 0; i < body.length; i += 900) parts.push(body.slice(i, i + 1100));
    parts.forEach((txt, k) => {
      const id = docs.length, tf = new Map(), words = tok(p.title + ' ' + txt);
      for (const w of words) tf.set(w, (tf.get(w) || 0) + 1);
      docs.push({ title: p.title, txt, len: words.length, first: k === 0, tt: new Set(tok(p.title)) });
      for (const [w, c] of tf) { df.set(w, (df.get(w) || 0) + 1); (post.get(w) || post.set(w, []).get(w)).push([id, c]); }
    });
  }
  const avg = docs.reduce((a, d) => a + d.len, 0) / Math.max(1, docs.length);
  index = { docs, df, post, avg, N: docs.length };
  return index;
}
// ---------- VF/VO aliases: a known variant in the question adds the wiki's canonical title ----------
let ALIAS = null;
function loadAlias(file = path.join(__dirname, 'alias.json')) {
  ALIAS = [];
  try { for (const g of JSON.parse(fs.readFileSync(file, 'utf8'))) for (const v of g) ALIAS.push([' ' + tok(v).join(' ') + ' ', g[0]]); } catch {}
  ALIAS = ALIAS.filter(([v]) => v.trim()).sort((a, b) => b[0].length - a[0].length);
  return ALIAS;
}
function aliasTitles(q) {
  if (!ALIAS) loadAlias();
  const t = ' ' + tok(q).join(' ') + ' ', add = new Set();
  for (const [v, c] of ALIAS) if (t.includes(v)) add.add(c);
  return add;
}
function expand(q) {
  const add = aliasTitles(q);
  return add.size ? q + ' ' + [...add].join(' ') : q;
}
function search(q, k = 4) {
  const canon = aliasTitles(q); q = expand(q);
  if (!index) build();
  const { docs, df, post, avg, N } = index; if (!N) return [];
  const qs = [...new Set(tok(q))], sc = new Map();
  for (const w of qs) {
    const pl = post.get(w); if (!pl) continue;
    const idf = Math.log(1 + (N - df.get(w) + .5) / (df.get(w) + .5));
    for (const [id, c] of pl) { const d = docs[id]; sc.set(id, (sc.get(id) || 0) + idf * c * 2.2 / (c + 1.2 * (.25 + .75 * d.len / avg))); }
  }
  // Bonus: the page title is in the question (e.g. "Hoth", "Bataille de Hoth")
  for (const [id, s] of sc) { const d = docs[id]; const hit = [...d.tt].filter(w => qs.includes(w)).length; if (hit && hit === d.tt.size) sc.set(id, s * (d.first ? 2.5 : 1.6)); }
  // Bonus: the page is the canonical title of a VF/VO alias found in the question
  if (canon.size) for (const [id, s] of sc) if (canon.has(docs[id].title)) sc.set(id, s * (docs[id].first ? 4 : 2));
  const seen = new Set(), out = [];
  for (const [id, s] of [...sc].sort((a, b) => b[1] - a[1])) { const d = docs[id]; if (seen.has(d.title)) continue; seen.add(d.title); out.push({ title: d.title, score: Math.round(s * 10) / 10, text: d.txt }); if (out.length >= k) break; }
  return out;
}
const ready = () => fs.existsSync(PAGES);

module.exports = { fetchAll, update, search, ready, meta, build, expand, loadAlias };

if (require.main === module) {
  const a = process.argv[2];
  if (a === '--full' || a === '--tout') fetchAll().catch(e => { console.error(e); process.exit(1); });
  else if (a === '--update' || a === '--maj') update().catch(e => { console.error(e); process.exit(1); });
  else if (a) { const t = Date.now(); const r = search(a); console.log(`(${Date.now() - t} ms)`); for (const x of r) console.log(`\n[${x.title}] ${x.score}\n${x.text.slice(0, 400)}`); }
}
