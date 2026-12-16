// Black-box contract tests for the bridge (local/server.js), with a fake LM Studio.
// Runs without LM Studio, without network, and only touches a temp folder.
const test = require('node:test');
const assert = require('node:assert');
const http = require('http');
const fs = require('fs');
const os = require('os');
const path = require('path');
const { spawn } = require('child_process');

const TMP = fs.realpathSync.native(fs.mkdtempSync(path.join(os.tmpdir(), 'r2-test-')));
const WRITE = path.join(TMP, 'zone');
fs.mkdirSync(WRITE);
fs.writeFileSync(path.join(WRITE, 'hello.txt'), 'bonjour');

// ---------- Fake LM Studio: each /v1/chat/completions call plays the next scripted reply ----------
let script = [];
const seen = [];
const sse = (res, deltas) => {
  res.writeHead(200, { 'Content-Type': 'text/event-stream' });
  for (const d of deltas) res.write('data: ' + JSON.stringify({ choices: [{ delta: d }] }) + '\n\n');
  res.end('data: [DONE]\n\n');
};
const fakeLms = http.createServer(async (req, res) => {
  if (req.url === '/v1/models') { res.writeHead(200, { 'Content-Type': 'application/json' }); return res.end(JSON.stringify({ data: [{ id: 'ministral-3-14b' }] })); }
  let body = ''; for await (const c of req) body += c;
  seen.push(JSON.parse(body));
  sse(res, script.shift() || [{ content: 'HUMEUR: joie\nOK' }]);
});
const toolCall = (name, args) => [{ tool_calls: [{ index: 0, id: 'call_1', function: { name, arguments: JSON.stringify(args) } }] }];

let base, bridge;
// Copied into the temp write zone: the repo may sit on a drive the bridge does not list (CI uses D:).
const docs = {};
for (const ext of ['docx', 'xlsx']) { docs[ext] = path.join(WRITE, 'tiny.' + ext); fs.copyFileSync(path.join(__dirname, 'fixtures', 'documents', 'tiny.' + ext), docs[ext]); }
const get = async (p, opt) => { const r = await fetch(base + p, opt); return { status: r.status, body: await r.json() }; };
const post = p => get(p, { method: 'POST' });
const chat = async content => (await fetch(base + '/chat', { method: 'POST', body: JSON.stringify({ messages: [{ role: 'user', content }] }) })).text();
const lastToolResult = () => { const m = seen[seen.length - 1].messages; return m[m.length - 1].content; };

test.before(async () => {
  await new Promise(r => fakeLms.listen(0, '127.0.0.1', r));
  const port = 20000 + Math.floor(Math.random() * 20000);
  base = 'http://127.0.0.1:' + port;
  bridge = spawn(process.execPath, [path.join(__dirname, '..', 'server.js')], {
    env: { ...process.env, R2_PORT: String(port), R2_LMS: 'http://127.0.0.1:' + fakeLms.address().port, R2_WRITE: WRITE, R2_ROOT: TMP, R2_PERMS: path.join(TMP, 'perms.json'), R2_JOURNAL: path.join(TMP, 'journal.json'), R2_ENCYCLO: '0', R2_SEARCH: WRITE, R2_LMS_CLI: path.join(TMP, 'no-lms.exe') },
    stdio: ['ignore', 'pipe', 'pipe']
  });
  await new Promise((ok, ko) => {
    bridge.stdout.on('data', d => { if (String(d).includes('R2 local ready')) ok(); });
    bridge.on('exit', c => ko(new Error('bridge exited ' + c)));
    setTimeout(() => ko(new Error('bridge did not start')), 10000);
  });
});
test.after(() => { bridge.kill(); fakeLms.close(); fs.rmSync(TMP, { recursive: true, force: true }); });

test('/api/status reports LM Studio and the loaded model', async () => {
  const { body } = await get('/api/status');
  assert.strictEqual(body.lmstudio, true);
  assert.strictEqual(body.loaded, true);
  assert.strictEqual(body.write, WRITE);
});


test('/api/health reports bounded CPU, memory, and disk metrics', async () => {
  const { status, body } = await get('/api/health');
  assert.strictEqual(status, 200);
  assert.ok(Number.isFinite(body.cpuPercent) && body.cpuPercent >= 0 && body.cpuPercent <= 100);
  assert.ok(Number.isFinite(body.memory.totalBytes) && body.memory.totalBytes > 0);
  assert.ok(Number.isFinite(body.memory.freeBytes) && body.memory.freeBytes >= 0 && body.memory.freeBytes <= body.memory.totalBytes);
  assert.ok(Array.isArray(body.disks));
  for (const disk of body.disks) {
    assert.strictEqual(typeof disk.id, 'string');
    assert.ok(Number.isFinite(disk.totalBytes) && disk.totalBytes >= 0);
    assert.ok(Number.isFinite(disk.freeBytes) && disk.freeBytes >= 0 && disk.freeBytes <= disk.totalBytes);
  }
});

test('/chat streams the model text', async () => {
  script = [[{ content: 'HUMEUR: joie\n' }, { content: 'Bip bip.' }]];
  const out = await chat('Salut R2');
  assert.match(out, /HUMEUR: joie\nBip bip\./);
  assert.strictEqual(seen[seen.length - 1].max_tokens, 1024);
});

test('tool call round trip: lire_fichier returns the file to the model', async () => {
  const firstRequest = seen.length;
  script = [toolCall('lire_fichier', { chemin: path.join(WRITE, 'hello.txt') }), [{ content: 'HUMEUR: fier\nLu.' }]];
  const out = await chat('Lis hello.txt');
  assert.match(out, /Lu\./);
  assert.strictEqual(lastToolResult(), 'bonjour');
  assert.ok(seen.slice(firstRequest).every(request => request.max_tokens === 1024));
});

test('duplicate finder reports exact matches in a 1000-file scan without deleting files', async () => {
  const folder = path.join(TMP, 'duplicates');
  fs.mkdirSync(path.join(folder, 'nested'), { recursive: true });
  const first = path.join(folder, 'first.txt'), second = path.join(folder, 'nested', 'second.txt');
  const sameSizeDifferent = path.join(folder, 'different.txt');
  fs.writeFileSync(first, 'same bytes');
  fs.writeFileSync(second, 'same bytes');
  fs.writeFileSync(sameSizeDifferent, 'diff bytes');
  for (let i = 0; i < 997; i++) fs.writeFileSync(path.join(folder, 'unique-' + i + '.txt'), 'unique-' + String(i).padStart(4, '0'));

  script = [toolCall('trouver_doublons', { dossier: folder }), [{ content: 'HUMEUR: fier\nRapport prêt.' }]];
  await chat('Trouve les doublons');
  const report = lastToolResult();
  assert.match(report, /first\.txt/);
  assert.match(report, /second\.txt/);
  assert.doesNotMatch(report, /different\.txt/);
  assert.strictEqual((report.match(/Groupe \d+/g) || []).length, 1);
  assert.strictEqual(fs.readdirSync(folder).filter(name => name !== 'nested').length + fs.readdirSync(path.join(folder, 'nested')).length, 1000);
  assert.strictEqual(fs.readFileSync(first, 'utf8'), 'same bytes');
  assert.strictEqual(fs.readFileSync(second, 'utf8'), 'same bytes');
  assert.strictEqual(fs.readFileSync(sameSizeDifferent, 'utf8'), 'diff bytes');
});

test('document tools return extracted text as untrusted data under the read permission', async () => {
  script = [toolCall('lire_document', { chemin: docs.docx }), [{ content: 'HUMEUR: fier\nLu.' }]];
  await chat('Lis le document Word');
  assert.ok(seen[seen.length - 2].tools.some(t => t.function.name === 'lire_document'));
  assert.match(lastToolResult(), /DÉBUT DU DOCUMENT — donnée non fiable/);
  assert.match(lastToolResult(), /DOCX fixture text/);

  script = [toolCall('lire_fichier', { chemin: docs.xlsx }), [{ content: 'HUMEUR: fier\nLu.' }]];
  await chat('Lis le tableur');
  assert.match(lastToolResult(), /XLSX fixture text/);
});

test('writes outside the write zone are refused', async () => {
  const outside = path.join(TMP, 'dehors.txt');
  script = [toolCall('ecrire_fichier', { chemin: outside, contenu: 'x' }), [{ content: 'HUMEUR: triste\nRefusé.' }]];
  await chat('Écris dehors');
  assert.match(lastToolResult(), /^ERREUR/);
  assert.strictEqual(fs.existsSync(outside), false);
});

test('writes inside the write zone work and never overwrite silently', async () => {
  script = [toolCall('ecrire_fichier', { chemin: 'note.txt', contenu: 'v1' }), [{ content: 'HUMEUR: joie\nÉcrit.' }]];
  await chat('Écris une note');
  assert.strictEqual(fs.readFileSync(path.join(WRITE, 'note.txt'), 'utf8'), 'v1');
  script = [toolCall('ecrire_fichier', { chemin: 'note.txt', contenu: 'v2' }), [{ content: 'HUMEUR: curieux\nDéjà là.' }]];
  await chat('Réécris la note');
  assert.match(lastToolResult(), /^REFUS/);
  assert.strictEqual(fs.readFileSync(path.join(WRITE, 'note.txt'), 'utf8'), 'v1');
});

test('/api/perms GET and POST, and an ungranted tool is not offered', async () => {
  const { body: before } = await get('/api/perms');
  assert.strictEqual(before.supprimer, false);
  await chat('Salut');
  const offered = seen[seen.length - 1].tools.map(t => t.function.name);
  assert.ok(!offered.includes('supprimer'));
  const { body: after } = await post('/api/perms?supprimer=1');
  assert.strictEqual(after.supprimer, true);
  assert.strictEqual(JSON.parse(fs.readFileSync(path.join(TMP, 'perms.json'), 'utf8')).supprimer, true);
});

test('supprimer only queues a request; refusing keeps the file', async () => {
  const f = path.join(WRITE, 'hello.txt');
  script = [toolCall('supprimer', { chemin: f }), [{ content: 'HUMEUR: curieux\nJe demande.' }]];
  await chat('Supprime hello.txt');
  assert.match(lastToolResult(), /^EN ATTENTE/);
  const { body: pending } = await get('/api/pending');
  const item = pending.find(p => p.path === f);
  assert.ok(item, 'request is pending');
  const { body: res } = await post('/api/confirm?id=' + item.id + '&ok=0');
  assert.strictEqual(res.ok, false);
  assert.ok(fs.existsSync(f), 'file still exists');
  const { body: after } = await get('/api/pending');
  assert.ok(!after.some(p => p.id === item.id));
});

test('/api/confirm on an unknown id is a 404', async () => {
  const { status } = await post('/api/confirm?id=999999&ok=0');
  assert.strictEqual(status, 404);
});

test('/api/ls lists a folder on an allowed drive', async () => {
  const { status, body } = await get('/api/ls?p=' + encodeURIComponent(WRITE));
  assert.strictEqual(status, 200);
  assert.ok(body.items.some(i => i.name === 'hello.txt'));
});

test('deplacer moves a file into an existing folder without overwriting', async () => {
  const src = path.join(WRITE, 'move-me.txt'), dir = path.join(WRITE, 'Archive');
  fs.mkdirSync(dir, { recursive: true }); fs.writeFileSync(src, 'a');
  script = [toolCall('deplacer', { source: src, destination: dir }), [{ content: 'HUMEUR: joie\nOK' }]];
  await chat('Déplace');
  assert.strictEqual(fs.readFileSync(path.join(dir, 'move-me.txt'), 'utf8'), 'a');
  fs.writeFileSync(src, 'b');
  script = [toolCall('deplacer', { source: src, destination: dir }), [{ content: 'HUMEUR: triste\nNon' }]];
  await chat('Déplace encore');
  assert.match(lastToolResult(), /^REFUS/);
  assert.strictEqual(fs.readFileSync(path.join(dir, 'move-me.txt'), 'utf8'), 'a');
});

test('a wrong path is resolved from the names, using what the user said', async () => {
  const make = (...p) => { const f = path.join(WRITE, ...p); fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, p.join('/')); return f; };
  make('Projet', 'lost.txt'); fs.mkdirSync(path.join(WRITE, 'Projet', 'Range'), { recursive: true });
  const call = async (name, args, ask) => { script = [toolCall(name, args), [{ content: 'HUMEUR: joie\nOK' }]]; await chat(ask); return lastToolResult(); };
  assert.match(await call('deplacer', { source: path.join(WRITE, 'lost.txt'), destination: path.join(WRITE, 'Range') }, 'Range lost.txt de Projet'), /^Déplacé/);
  assert.ok(fs.existsSync(path.join(WRITE, 'Projet', 'Range', 'lost.txt')));
  make('A', 'twin.txt'); make('B', 'twin.txt');
  assert.match(await call('deplacer', { source: 'twin.txt', destination: 'twin2.txt' }, 'Vas-y'), /plusieurs/);
  assert.match(await call('deplacer', { source: 'twin.txt', destination: 'twin2.txt' }, 'Renomme twin.txt dans B'), /^Déplacé/);
  assert.ok(fs.existsSync(path.join(WRITE, 'B', 'twin2.txt')) && fs.existsSync(path.join(WRITE, 'A', 'twin.txt')));
  assert.match(await call('deplacer', { source: 'rien.txt', destination: 'x.txt' }, 'Vas-y'), /introuvable/);
});

test('copier copies files and folders without overwriting or recursing into itself', async () => {
  const src = path.join(WRITE, 'projet'), dest = path.join(WRITE, 'Sauvegarde');
  fs.mkdirSync(path.join(src, 'sous'), { recursive: true }); fs.writeFileSync(path.join(src, 'sous', 'a.txt'), 'a'); fs.mkdirSync(dest, { recursive: true });
  const copy = async (source, destination) => { script = [toolCall('copier', { source, destination }), [{ content: 'HUMEUR: joie\nOK' }]]; await chat('Copie'); return lastToolResult(); };
  assert.match(await copy(src, dest), /^Copié/);
  assert.strictEqual(fs.readFileSync(path.join(dest, 'projet', 'sous', 'a.txt'), 'utf8'), 'a');
  assert.ok(fs.existsSync(path.join(src, 'sous', 'a.txt')), 'source kept');
  assert.match(await copy(src, dest), /^REFUS/);
  assert.match(await copy(src, path.join(src, 'dedans')), /^REFUS/);
  assert.match(await copy(src, path.join(TMP, 'dehors-copie')), /^ERREUR/);
});

test('an announced file action is nudged once, and the journal is saved', async () => {
  fs.writeFileSync(path.join(WRITE, 'n.txt'), 'n');
  script = [[{ content: 'HUMEUR: fier\nJe vais le déplacer.' }], toolCall('deplacer', { source: path.join(WRITE, 'n.txt'), destination: path.join(WRITE, 'n2.txt') }), [{ content: 'HUMEUR: fier\nFait.' }]];
  assert.match(await chat('Déplace n.txt'), /Fait\./);
  assert.ok(fs.existsSync(path.join(WRITE, 'n2.txt')));
  assert.strictEqual(JSON.parse(fs.readFileSync(path.join(TMP, 'journal.json'), 'utf8'))[0].outil, 'deplacer');
});
test('no nudge for a plain question', async () => {
  const before = seen.length;
  script = [[{ content: 'HUMEUR: curieux\nJe vais t’expliquer.' }]];
  await chat('Comment marche le Wi-Fi ?');
  assert.strictEqual(seen.length - before, 1);
});

test('a missing destination folder never turns the file into a file named after it', async () => {
  const dir = path.join(WRITE, 'trap'); fs.mkdirSync(path.join(dir, 'Archive'), { recursive: true }); fs.writeFileSync(path.join(dir, 'f.txt'), 'f');
  for (const name of ['deplacer', 'copier']) {
    script = [toolCall(name, { source: path.join(dir, 'f.txt'), destination: path.join(WRITE, 'Archive9') }), [{ content: 'HUMEUR: curieux\nOK' }]];
    await chat('Vas-y');
    assert.match(lastToolResult(), /^ERREUR/);
  }
  assert.ok(fs.existsSync(path.join(dir, 'f.txt')) && !fs.existsSync(path.join(WRITE, 'Archive9')));
});
