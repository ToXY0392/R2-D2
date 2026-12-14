const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const html = fs.readFileSync(path.join(__dirname, '..', '..', 'index.html'), 'utf8');
const match = html.match(/function reactionOutcome\([\s\S]*?\n\}/);
assert.ok(match, 'reaction-game timing rule exists');
const reactionOutcome = vm.runInNewContext('(' + match[0] + ')');

test('reaction game rejects a tap before the signal', () => {
  const result = reactionOutcome('waiting', 1000, 999);
  assert.strictEqual(result.early, true);
  assert.strictEqual(result.time, 0);
  assert.strictEqual(result.fast, false);
});

test('reaction game records time and awards the fast threshold inclusively', () => {
  const fast = reactionOutcome('ready', 1000, 1350);
  assert.strictEqual(fast.early, false);
  assert.strictEqual(fast.time, 350);
  assert.strictEqual(fast.fast, true);
  const normal = reactionOutcome('ready', 1000, 1351);
  assert.strictEqual(normal.time, 351);
  assert.strictEqual(normal.fast, false);
});

test('reaction game achievements use the existing achievements list', () => {
  assert.match(html, /id="reactionStart"/);
  assert.match(html, /id="reactionStatus" aria-live="polite"/);
  assert.match(html, /nom:'Réflexes de droïde'/);
  assert.match(html, /nom:'Réflexes éclair'/);
  assert.match(html, /r2_reaction_played/);
});
