// LM Studio watchdog: the bridge restarts LM Studio (through the `lms` CLI) when it stops.
// Uses fixtures/fake-lms-cli.js and fixtures/fake-lms-server.js instead of the real LM Studio.
const test = require('node:test');
const assert = require('node:assert');
const fs = require('fs');
const os = require('os');
const path = require('path');
const net = require('net');
const { spawn } = require('child_process');

const TMP = fs.realpathSync.native(fs.mkdtempSync(path.join(os.tmpdir(), 'r2-wd-')));
const CLI = path.join(__dirname, 'fixtures', 'fake-lms-cli.js');
const freePort = () => new Promise(r => { const s = net.createServer().listen(0, '127.0.0.1', () => { const p = s.address().port; s.close(() => r(p)); }); });
const bridges = [];

async function startBridge(extraEnv) {
  const port = await freePort(), lmsPort = await freePort();
  const b = spawn(process.execPath, [path.join(__dirname, '..', 'server.js')], {
    env: { ...process.env, R2_PORT: String(port), R2_LMS: 'http://127.0.0.1:' + lmsPort, R2_LMS_CLI: CLI, FAKE_LMS_PORT: String(lmsPort),
      R2_WRITE: TMP, R2_ROOT: TMP, R2_PERMS: path.join(TMP, 'perms-' + port + '.json'), R2_ENCYCLO: '0', ...extraEnv },
    stdio: ['ignore', 'pipe', 'pipe']
  });
  bridges.push(b);
  await new Promise((ok, ko) => { b.stdout.on('data', d => String(d).includes('R2 local ready') && ok()); setTimeout(() => ko(new Error('no start')), 10000); });
  const base = 'http://127.0.0.1:' + port;
  return {
    base, lms: 'http://127.0.0.1:' + lmsPort,
    chat: async () => (await fetch(base + '/chat', { method: 'POST', body: JSON.stringify({ messages: [{ role: 'user', content: 'Salut' }] }) })).text(),
    status: async () => (await (await fetch(base + '/api/status')).json()),
    perms: q => fetch(base + '/api/perms?' + q, { method: 'POST' })
  };
}
const quit = async url => { try { await fetch(url + '/quit'); } catch {} await new Promise(r => setTimeout(r, 300)); };

test.after(() => { for (const b of bridges) b.kill(); fs.rmSync(TMP, { recursive: true, force: true }); });

test('LM Studio stopped: the bridge restarts it and the answer still arrives', async () => {
  const br = await startBridge();
  const out = await br.chat();                       // nothing listens yet → watchdog starts the fake server
  assert.match(out, /De retour !/);
  const st = await br.status();
  assert.strictEqual(st.lmstudio, true);
  assert.strictEqual(st.watchdog.state, 'ok');
  assert.ok(st.watchdog.attempts >= 1);
  await quit(br.lms);                                // stop it again mid-session
  assert.match(await br.chat(), /De retour !/);
  await quit(br.lms);
});

test('permission "relance" off: no restart, a clear error instead', async () => {
  const br = await startBridge();
  await br.perms('relance=0');
  const out = await br.chat();
  assert.match(out, /ERREUR/);
  const st = await br.status();
  assert.strictEqual(st.lmstudio, false);
  assert.strictEqual(st.watchdog.on, false);
});

test('a failing restart gives up after 3 attempts (no loop)', async () => {
  const br = await startBridge({ FAKE_LMS_FAIL: '1' });
  for (let i = 0; i < 5; i++) assert.match(await br.chat(), /ERREUR/);
  const st = await br.status();
  assert.strictEqual(st.watchdog.attempts, 3);
  assert.strictEqual(st.watchdog.state, 'failed');
  assert.match(st.watchdog.lastError, /failure/);
});
