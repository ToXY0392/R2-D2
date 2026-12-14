const test = require('node:test');
const assert = require('node:assert');
const fs = require('fs');
const os = require('os');
const path = require('path');
const { readDocument } = require('../docs');

const TMP = fs.mkdtempSync(path.join(os.tmpdir(), 'r2-docs-'));
const FIXTURES = path.join(__dirname, 'fixtures', 'documents');
const fixtures = {
  pdf: path.join(FIXTURES, 'tiny.pdf'),
  docx: path.join(FIXTURES, 'tiny.docx'),
  xlsx: path.join(FIXTURES, 'tiny.xlsx')
};

test.after(() => fs.rmSync(TMP, { recursive: true, force: true }));

test('reads text from PDF, DOCX, and XLSX fixtures in isolated child processes', async () => {
  assert.match(await readDocument(fixtures.pdf), /PDF fixture text/);
  assert.match(await readDocument(fixtures.docx), /DOCX fixture text/);
  assert.match(await readDocument(fixtures.xlsx), /XLSX fixture text/);
});

test('rejects a 50 MB document before starting its parser process', () => {
  const file = path.join(TMP, 'oversize.pdf');
  const fd = fs.openSync(file, 'w');
  fs.ftruncateSync(fd, 50 * 1024 * 1024);
  fs.closeSync(fd);
  assert.throws(() => readDocument(file), /20 Mo/);
});
