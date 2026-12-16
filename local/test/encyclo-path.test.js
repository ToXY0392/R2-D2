const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const { spawnSync } = require('node:child_process');

const root = path.join(__dirname, '..', '..');
const encyclopedia = path.join(root, 'local', 'encyclo.js');

test('encyclopedia uses the configured data directory', () => {
  const dataDir = fs.mkdtempSync(path.join(os.tmpdir(), 'r2-encyclo-'));
  try {
    fs.writeFileSync(path.join(dataDir, 'pages.jsonl'), '');
    const result = spawnSync(process.execPath, [
      '-e',
      `process.stdout.write(String(require(${JSON.stringify(encyclopedia)}).ready()));`,
    ], {
      encoding: 'utf8',
      env: { ...process.env, R2_ENCYCLO_DIR: dataDir },
    });

    assert.equal(result.status, 0, result.stderr);
    assert.equal(result.stdout, 'true');
  } finally {
    fs.rmSync(dataDir, { recursive: true, force: true });
  }
});
