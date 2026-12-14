// VF/VO alias table: valid file and query expansion (no encyclopedia data needed).
const test = require('node:test');
const assert = require('node:assert');
const fs = require('fs');
const path = require('path');
const E = require('../encyclo');

const groups = JSON.parse(fs.readFileSync(path.join(__dirname, '..', 'alias.json'), 'utf8'));

test('alias.json is a list of non-empty string groups', () => {
  assert.ok(Array.isArray(groups) && groups.length >= 250, 'at least 250 groups');
  for (const g of groups) {
    assert.ok(Array.isArray(g) && g.length >= 1);
    for (const v of g) assert.strictEqual(typeof v, 'string');
  }
  const canon = groups.map(g => g[0]);
  assert.strictEqual(new Set(canon).size, canon.length, 'canonical titles are unique');
});

test('VO and VF names expand to the same canonical title', () => {
  assert.match(E.expand('Qui est Darth Vader ?'), /Anakin Skywalker$/);
  assert.match(E.expand('Parle-moi de Dark Vador'), /Anakin Skywalker$/);
  assert.match(E.expand('Le Millennium Falcon'), /Faucon Millenium$/);
  assert.match(E.expand('la Death Star'), /Étoile de la Mort$/);
});

test('no alias, no change', () => {
  assert.strictEqual(E.expand('Bonjour, comment vas-tu ?'), 'Bonjour, comment vas-tu ?');
  assert.strictEqual(E.expand('Qui est Talvor Neskaan ?'), 'Qui est Talvor Neskaan ?');
});
