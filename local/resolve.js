// Finds what the model meant: it often writes a wrong full path, but the right names.
const fs = require('fs'), path = require('path');

const flat = s => String(s).normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/’/g, "'").toLowerCase();
const SKIP = /^(node_modules|\.git|appdata|windows|\$recycle\.bin|system volume information)$/i;
// French names the user says for Windows folders.
const SPOKEN = { desktop: 'bureau', downloads: 'telechargements', pictures: 'images', music: 'musique', videos: 'videos' };
const segments = p => String(p).split(/[\\/]+/).filter(s => s && !/^[a-z]:$/i.test(s));
// Whole words only: a folder called "A" is not named by "vas-y".
const said = (word, asked) => new RegExp('(^|[^a-z0-9])' + word.replace(/[.*+?^${}()|[\]\\]/g, '\\$&') + '($|[^a-z0-9-])').test(asked);
const mentioned = (name, asked) => said(flat(name), asked) || (!!SPOKEN[flat(name)] && said(SPOKEN[flat(name)], asked));

// Every item called `name` below the roots, shallow first.
function findByName(name, roots, budget = 4000) {
  const want = flat(name), found = new Map(), seen = new Set(), until = Date.now() + budget;
  const queue = roots.map(r => [r, 0]);
  while (queue.length && found.size < 30 && Date.now() < until) {
    const [dir, depth] = queue.shift();
    if (seen.has(dir.toLowerCase())) continue;
    seen.add(dir.toLowerCase());
    let list; try { list = fs.readdirSync(dir, { withFileTypes: true }); } catch { continue; }
    for (const e of list) {
      if (SKIP.test(e.name) || e.name.startsWith('.')) continue;
      const full = path.join(dir, e.name);
      if (flat(e.name) === want) found.set(full.toLowerCase(), { full, isDir: e.isDirectory() });
      if (e.isDirectory() && depth < 5) queue.push([full, depth + 1]);
    }
  }
  return [...found.values()];
}

// Higher is better: parent folders the user named count most, then those the model wrote.
function score(full, given, asked) {
  const parents = segments(path.dirname(full)), wrote = new Set(segments(given).map(flat));
  return parents.reduce((n, p) => n + (mentioned(p, asked) ? 10 : 0) + (wrote.has(flat(p)) ? 1 : 0), 0);
}

function best(candidates, given, asked) {
  if (!candidates.length) return null;
  const ranked = candidates.map(c => ({ ...c, s: score(c.full, given, asked) })).sort((a, b) => b.s - a.s);
  if (ranked.length === 1 || ranked[0].s > ranked[1].s) return ranked[0];
  const tied = ranked.filter(c => c.s === ranked[0].s).slice(0, 6).map(c => '- ' + c.full).join('\n');
  throw new Error('plusieurs éléments correspondent, demande lequel à l’utilisateur :\n' + tied);
}

/** An existing item: the given path if it exists, otherwise the best match by name. */
function existing(given, { roots, asked, folder = false }) {
  if (path.isAbsolute(given) && fs.existsSync(given) && (!folder || fs.statSync(given).isDirectory())) return path.resolve(given);
  const parts = segments(given);
  if (!parts.length) throw new Error('chemin vide');
  const name = parts[parts.length - 1];
  const root = roots.find(r => flat(path.basename(r)) === flat(name) || SPOKEN[flat(path.basename(r))] === flat(name));
  if (root && folder) return root;
  const hit = best(findByName(name, roots).filter(c => !folder || c.isDir), given, asked);
  if (!hit) throw new Error('introuvable : « ' + name + ' » n’existe pas dans les dossiers de l’utilisateur.');
  return hit.full;
}

/** Where `source` goes when moved or copied to what the model wrote. */
function destination(given, source, { roots, asked }) {
  const abs = path.isAbsolute(given) ? path.resolve(given) : null;
  if (abs && fs.existsSync(abs)) return abs;
  const parts = segments(given), name = parts[parts.length - 1], home = path.dirname(source);
  if (!name) throw new Error('destination vide');
  const near = path.join(home, name);
  if (fs.existsSync(near) && fs.statSync(near).isDirectory()) return near;
  // "name.ext" (or a folder copied under a new name) is a new item; anything else names a folder.
  const isNewName = !!path.extname(name) || fs.statSync(source).isDirectory();
  if (!isNewName) return existing(given, { roots, asked, folder: true });
  // Same name, folders written in the wrong order: take the one the user named next to the source.
  if (flat(name) === flat(path.basename(source)) && !(abs && fs.existsSync(path.dirname(abs)))) {
    const sub = parts.slice(0, -1).reverse().map(p => path.join(home, p)).find(d => mentioned(path.basename(d), asked) && fs.existsSync(d) && fs.statSync(d).isDirectory());
    if (sub) return sub;
  }
  if (!abs) return parts.length > 1 ? path.join(existing(parts.slice(0, -1).join('\\'), { roots, asked, folder: true }), name) : near;
  const parent = path.dirname(abs), parentName = path.basename(parent);
  // A new name stays next to its source unless the user named the other folder.
  if (mentioned(path.basename(home), asked) && !mentioned(parentName, asked)) return near;
  if (fs.existsSync(parent)) return abs;
  const sibling = path.join(home, parentName);
  return path.join(fs.existsSync(sibling) ? sibling : existing(parent, { roots, asked, folder: true }), name);
}

/** A new file or folder: keep the path if its parent exists, otherwise find that parent. */
function creation(given, { roots, asked }) {
  const parts = segments(given), name = parts[parts.length - 1];
  if (!name) throw new Error('chemin vide');
  if (path.isAbsolute(given) && fs.existsSync(path.dirname(given))) return path.resolve(given);
  if (parts.length < 2) return given;
  // A parent that exists nowhere is a new folder: keep the path as written.
  try { return path.join(existing(parts.slice(0, -1).join('\\'), { roots, asked, folder: true }), name); }
  catch (e) { if (/^introuvable/.test(e.message)) return given; throw e; }
}

module.exports = { flat, existing, destination, creation };
