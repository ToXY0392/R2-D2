const fs = require('fs');
const path = require('path');
const { spawn } = require('child_process');

const MAX_FILE_BYTES = 20 * 1024 * 1024;
const MAX_OUTPUT_CHARS = 200000;
const MAX_TIME_MS = 10000;
const MAX_STDOUT_CHARS = MAX_OUTPUT_CHARS * 6 + 1024;
const FORMATS = new Set(['.pdf', '.docx', '.xlsx']);

function readDocument(file) {
  const absolute = path.resolve(file);
  const ext = path.extname(absolute).toLowerCase();
  if (!FORMATS.has(ext)) throw new Error('Format non pris en charge : PDF, DOCX et XLSX uniquement.');
  const stat = fs.statSync(absolute);
  if (!stat.isFile()) throw new Error('Le chemin ne désigne pas un fichier.');
  if (stat.size > MAX_FILE_BYTES) throw new Error('Document trop volumineux : limite de 20 Mo.');

  return new Promise((resolve, reject) => {
    const child = spawn(process.execPath, ['--max-old-space-size=256', path.join(__dirname, 'docs-worker.js')], {
      windowsHide: true,
      stdio: ['pipe', 'pipe', 'pipe']
    });
    let stdout = '', stderr = '', settled = false;
    const finish = (error, value) => {
      if (settled) return;
      settled = true;
      clearTimeout(timer);
      if (error) reject(error);
      else resolve(value);
    };
    const timer = setTimeout(() => {
      child.kill();
      finish(new Error('Analyse du document interrompue après 10 secondes.'));
    }, MAX_TIME_MS);

    child.stdout.setEncoding('utf8');
    child.stdout.on('data', chunk => {
      stdout += chunk;
      if (stdout.length > MAX_STDOUT_CHARS) {
        child.kill();
        finish(new Error('Résultat du document trop volumineux.'));
      }
    });
    child.stderr.setEncoding('utf8');
    child.stderr.on('data', chunk => { if (stderr.length < 4096) stderr += chunk.slice(0, 4096 - stderr.length); });
    child.on('error', error => finish(new Error('Impossible de lancer le lecteur de documents : ' + error.message)));
    child.on('close', code => {
      if (settled) return;
      if (code !== 0) return finish(new Error('Échec de lecture du document.' + (stderr.trim() ? ' ' + stderr.trim().slice(0, 300) : '')));
      try {
        const result = JSON.parse(stdout);
        finish(null, String(result.text || '').slice(0, MAX_OUTPUT_CHARS));
      } catch (error) {
        finish(new Error('Réponse invalide du lecteur de documents : ' + error.message));
      }
    });
    child.stdin.end(JSON.stringify({ file: absolute, format: ext }));
  });
}

module.exports = { readDocument };
