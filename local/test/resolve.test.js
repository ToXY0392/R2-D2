const test = require('node:test'), assert = require('assert');
const fs = require('fs'), path = require('path'), os = require('os');
const R = require('../resolve');

test('folders written in the wrong order resolve to the one the user named', () => {
  const zone = fs.mkdtempSync(path.join(os.tmpdir(), 'r2-resolve-')), bench = path.join(zone, 'R2 bench');
  fs.mkdirSync(path.join(bench, 'Archive'), { recursive: true }); fs.writeFileSync(path.join(bench, 'note.txt'), 'n');
  const got = R.destination(path.join(zone, 'Archive', 'R2 bench', 'note.txt'), path.join(bench, 'note.txt'),
    { roots: [zone], asked: R.flat('Déplace note.txt dans le dossier Archive de R2 bench') });
  assert.strictEqual(got, path.join(bench, 'Archive'));
  fs.rmSync(zone, { recursive: true, force: true });
});
