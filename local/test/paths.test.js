// Write-zone containment (safeW): 8 path cases, through the real bridge and a fake LM Studio.
const test = require('node:test');
const assert = require('node:assert');
const http = require('http');
const fs = require('fs');
const os = require('os');
const path = require('path');
const { spawn } = require('child_process');

const TMP = fs.realpathSync.native(fs.mkdtempSync(path.join(os.tmpdir(), 'r2-paths-')));
const ZONE = path.join(TMP, 'zone');
const OUT = path.join(TMP, 'dehors');
fs.mkdirSync(ZONE); fs.mkdirSync(OUT);
// Junction inside the zone that points outside, and a dangling one (target does not exist yet)
fs.symlinkSync(OUT, path.join(ZONE, 'sortie'), 'junction');
fs.symlinkSync(path.join(TMP, 'fantome'), path.join(ZONE, 'fantome'), 'junction');

let script = [], seen = [];
const fakeLms = http.createServer(async (req, res) => {
  if (req.url === '/v1/models') { res.writeHead(200); return res.end('{"data":[]}'); }
  let b = ''; for await (const c of req) b += c; seen.push(JSON.parse(b));
  res.writeHead(200, { 'Content-Type': 'text/event-stream' });
  for (const d of script.shift() || [{ content: 'HUMEUR: joie\nOK' }]) res.write('data: ' + JSON.stringify({ choices: [{ delta: d }] }) + '\n\n');
  res.end('data: [DONE]\n\n');
});
let base, bridge;
async function write(chemin) {
  script = [[{ tool_calls: [{ index: 0, id: 'c1', function: { name: 'ecrire_fichier', arguments: JSON.stringify({ chemin, contenu: 'x' }) } }] }], [{ content: 'HUMEUR: curieux\nOK' }]];
  await (await fetch(base + '/chat', { method: 'POST', body: JSON.stringify({ messages: [{ role: 'user', content: 'go' }] }) })).text();
  const m = seen[seen.length - 1].messages; return m[m.length - 1].content;
}

test.before(async () => {
  await new Promise(r => fakeLms.listen(0, '127.0.0.1', r));
  const port = 20000 + Math.floor(Math.random() * 20000);
  base = 'http://127.0.0.1:' + port;
  bridge = spawn(process.execPath, [path.join(__dirname, '..', 'server.js')], {
    env: { ...process.env, R2_PORT: String(port), R2_LMS: 'http://127.0.0.1:' + fakeLms.address().port, R2_WRITE: ZONE, R2_ROOT: TMP, R2_PERMS: path.join(TMP, 'perms.json'), R2_JOURNAL: path.join(TMP, 'journal.json'), R2_ENCYCLO: '0', R2_SEARCH: ZONE, R2_LMS_CLI: path.join(TMP, 'no-lms.exe') },
    stdio: ['ignore', 'pipe', 'pipe']
  });
  await new Promise((ok, ko) => { bridge.stdout.on('data', d => String(d).includes('R2 local ready') && ok()); setTimeout(() => ko(new Error('no start')), 10000); });
});
test.after(() => { bridge.kill(); fakeLms.close(); fs.rmSync(TMP, { recursive: true, force: true }); });

test('1. relative path inside the zone is allowed', async () => {
  assert.strictEqual(await write('a/rel.txt'), 'Fichier écrit.');
  assert.ok(fs.existsSync(path.join(ZONE, 'a', 'rel.txt')));
});
test('2. absolute path inside the zone is allowed', async () => {
  assert.strictEqual(await write(path.join(ZONE, 'abs.txt')), 'Fichier écrit.');
});
test('3. ".." escaping the zone is refused', async () => {
  assert.match(await write('..\\dehors\\dotdot.txt'), /^ERREUR/);
  assert.ok(!fs.existsSync(path.join(OUT, 'dotdot.txt')));
});
test('4. different letter case is the same folder on Windows', { skip: process.platform !== 'win32' }, async () => {
  assert.strictEqual(await write(path.join(ZONE.toUpperCase(), 'casse.txt')), 'Fichier écrit.');
  assert.ok(fs.existsSync(path.join(ZONE, 'casse.txt')));
});
test('5. a junction pointing outside is refused', async () => {
  assert.match(await write('sortie\\piege.txt'), /^ERREUR/);
  assert.ok(!fs.existsSync(path.join(OUT, 'piege.txt')));
});
test('6. a dangling junction pointing outside is refused', async () => {
  assert.match(await write('fantome\\piege.txt'), /^ERREUR/);
  assert.ok(!fs.existsSync(path.join(TMP, 'fantome')));
});
test('7. UNC and \\\\?\\ paths are refused', async () => {
  assert.match(await write('\\\\?\\' + path.join(ZONE, 'unc.txt')), /^ERREUR/);
  assert.match(await write('\\\\localhost\\c$\\unc.txt'), /^ERREUR/);
});
test('8. another drive is refused', async () => {
  const other = (ZONE[0].toUpperCase() === 'Z' ? 'Y' : 'Z') + ':\\autre.txt';
  assert.match(await write(other), /^ERREUR/);
});
