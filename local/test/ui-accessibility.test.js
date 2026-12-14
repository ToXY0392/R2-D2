const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

const html = fs.readFileSync(path.join(__dirname, '..', '..', 'index.html'), 'utf8');

test('responsive layout covers both desktop and small-screen widths', () => {
  assert.match(html, /@media\(min-width:901px\)/);
  assert.match(html, /@media\(max-width:900px\)/);
  assert.match(html, /width:calc\(100vw - 32px\)/);
});

test('keyboard focus and reduced-motion preferences are respected', () => {
  assert.match(html, /:focus-visible\{outline:3px solid #ffe066/);
  assert.match(html, /prefers-reduced-motion:reduce\)\{\*,\*::before,\*::after\{animation:none!important/);
  assert.match(html, /const motionPreference=matchMedia\('\(prefers-reduced-motion: reduce\)'\)/);
  assert.match(html, /const still=motionPreference\.matches/);
});

test('classic blue and yellow accents remain unchanged', () => {
  assert.match(html, /--holo:#6fd8ff/);
  assert.match(html, /#ffe066/);
});
